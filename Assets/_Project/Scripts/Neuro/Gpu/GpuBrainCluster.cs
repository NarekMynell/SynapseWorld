using System;
using System.Collections.Generic;
using SynapseWorld.Neuro.Configs;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Simulation;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Neuro.Gpu
{
    // Runs every whole-brain network of one connectome on the GPU in lockstep. Connectivity is uploaded once; each
    // animal has its own state, input ring, Poisson drive and spike monitors. A spike takes the synaptic delay to
    // arrive, so one dispatch integrates a whole delay period, and only living animals cost threads. Monitored spike
    // counts come back with an asynchronous readback every frame, so motor programs read rates that are one or two
    // frames old, like any biological sensorimotor delay of tens of milliseconds.
    internal sealed class GpuBrainCluster : IGpuBrainCluster, IGpuBrainHost, ISimulationStep, ISimulationLoad, IDisposable
    {
        private const int StimulusSlots = 8192;
        private const int UserMonitorSlots = 256;
        private const int GroupSize = 64;
        private const int MaxSynapseCount = 8191;
        private const int MaxWindow = 31;
        private const int MaxAnimals = 8;
        private const int SpikeListStart = 2;

        private readonly string[] _sensoryPrefixes = { "grn.", "orn.", "photo.", "jo.", "mechano.", "thermo.", "hygro." };
        private readonly string[] _monitorPrefixes = { "dn.", "motor." };

        private static readonly int CellsId = Shader.PropertyToID("_Cells");
        private static readonly int AnimalsId = Shader.PropertyToID("_Animals");
        private static readonly int ActiveMaskId = Shader.PropertyToID("_ActiveMask");
        private static readonly int DrivesId = Shader.PropertyToID("_Drives");
        private static readonly int MonitorsId = Shader.PropertyToID("_Monitors");
        private static readonly int RingId = Shader.PropertyToID("_Ring");
        private static readonly int SpikeCapacityId = Shader.PropertyToID("_SpikeCapacity");
        private static readonly int GroupsId = Shader.PropertyToID("_Groups");
        private static readonly int DtId = Shader.PropertyToID("_Dt");
        private static readonly int SynapticDecayId = Shader.PropertyToID("_SynapticDecay");
        private static readonly int MembraneDecayId = Shader.PropertyToID("_MembraneDecay");
        private static readonly int NoiseChanceId = Shader.PropertyToID("_NoiseChance");
        private static readonly int NoiseWeightsId = Shader.PropertyToID("_NoiseWeights");
        private static readonly int WindowId = Shader.PropertyToID("_Window");
        private static readonly int ReceptorSlotsId = Shader.PropertyToID("_ReceptorSlots");
        private static readonly int CrossId = Shader.PropertyToID("_Cross");
        private static readonly int ThresholdId = Shader.PropertyToID("_Threshold");
        private static readonly int ResetId = Shader.PropertyToID("_Reset");
        private static readonly int WeightPerSynapseId = Shader.PropertyToID("_WeightPerSynapse");
        private static readonly int PoissonWeightId = Shader.PropertyToID("_PoissonWeight");
        private static readonly int RefractoryStepsId = Shader.PropertyToID("_RefractorySteps");
        private static readonly int CalciumDecayId = Shader.PropertyToID("_CalciumDecay");
        private static readonly int CalciumPerSpikeId = Shader.PropertyToID("_CalciumPerSpike");
        private static readonly int AdaptationDecayId = Shader.PropertyToID("_AdaptationDecay");
        private static readonly int AdaptationPerSpikeId = Shader.PropertyToID("_AdaptationPerSpike");
        private static readonly int AdaptationLeakId = Shader.PropertyToID("_AdaptationLeak");
        private static readonly int CellSlotsId = Shader.PropertyToID("_CellSlots");
        private static readonly int RatesId = Shader.PropertyToID("_Rates");
        private static readonly int StateId = Shader.PropertyToID("_State");
        private static readonly int InputRingId = Shader.PropertyToID("_InputRing");
        private static readonly int SpikesId = Shader.PropertyToID("_Spikes");
        private static readonly int MonitorCountsId = Shader.PropertyToID("_MonitorCounts");
        private static readonly int RowStartId = Shader.PropertyToID("_RowStart");
        private static readonly int EdgesId = Shader.PropertyToID("_Edges");
        private static readonly int StepId = Shader.PropertyToID("_Step");
        private static readonly int ParityId = Shader.PropertyToID("_Parity");
        private static readonly int ReadSlotId = Shader.PropertyToID("_ReadSlot");
        private static readonly int WriteSlotId = Shader.PropertyToID("_WriteSlot");

        private readonly NeuroConfig _config;
        private readonly IGpuBrainInstanceFactory _instanceFactory;
        private readonly Queue<float> _readbackDurations = new Queue<float>();
        private readonly Vector4[] _noiseWeights = new Vector4[MaxAnimals / 4];
        private readonly float[] _backgroundLevels = new float[MaxAnimals];
        private IConnectome _connectome;
        private SpikingNetworkSettings _settings;
        private IGpuBrainInstance[] _instances;
        private GraphicsBuffer _rowStart, _edges, _cellSlots, _rates, _state, _inputRing, _spikes, _monitorCounts;
        private CommandBuffer _commands;
        private Vector2Int[] _slots;
        private float[] _rateStaging;
        private int[] _monitorCells;
        private int _cells, _drives, _monitors, _sensorySlots, _nextStimulusSlot, _baseMonitors, _nextMonitorSlot;
        private int _ring, _delaySteps, _refractorySteps, _window, _parity;
        private int _integrate, _propagate, _clear;
        private long _step, _firstStep;
        private double _pending;
        private float _frameDuration;
        private bool _ratesDirty;
        private bool _slotsDirty;

        // Kept, so that asking for the counts every frame makes no new delegate.
        private readonly Action<AsyncGPUReadbackRequest> _onMonitorsRead;

        public GpuBrainCluster(NeuroConfig config, IGpuBrainInstanceFactory instanceFactory)
        {
            _onMonitorsRead = OnMonitorsRead;
            _config = config;
            _instanceFactory = instanceFactory;
        }

        public SimulationPhase Phase => SimulationPhase.Neural;

        public bool IsSupported => SystemInfo.supportsComputeShaders && _config.SpikingBrain != null;

        public float Lag { get; private set; } = 1f;

        public double Time => (_step - _firstStep) * (double)_config.GpuTimeStep;

        public int Cells => _cells;

        public GraphicsBuffer State => _state;

        public bool TryAcquire(IConnectome connectome, SpikingNetworkSettings settings, out INeuralNetwork network)
        {
            network = null;
            if (!IsSupported) return false;
            if (_connectome == null) Initialise(connectome, settings);
            else if (!ReferenceEquals(_connectome, connectome)) return false;

            for (var animal = 0; animal < _instances.Length; animal++)
            {
                if (_instances[animal] != null) continue;
                ResetAnimal(animal);
                _backgroundLevels[animal] = 1f;
                _instances[animal] = _instanceFactory.Create(this, animal, connectome);
                network = _instances[animal];
                return true;
            }

            return false;
        }

        public void Release(INeuralNetwork network)
        {
            if (!(network is IGpuBrainInstance instance) || _instances == null) return;
            if (!ReferenceEquals(_instances[instance.Animal], instance)) return;
            Array.Clear(_rateStaging, instance.Animal * _drives, _drives);
            _ratesDirty = true;
            _instances[instance.Animal] = null;
        }

        public void Advance(float seconds)
        {
            if (_connectome == null || ActiveMask() == 0u)
            {
                Lag = 1f;
                return;
            }

            var dt = _config.GpuTimeStep;
            _pending += seconds;
            var wanted = (int)(_pending / dt);
            var steps = Mathf.Min(wanted, _config.MaxStepsPerFrame);
            Lag = steps > 0 ? Mathf.Max(1f, (float)wanted / steps) : 1f;
            _pending -= wanted * dt;
            if (steps == 0) return;

            if (_slotsDirty)
            {
                _cellSlots.SetData(_slots);
                _slotsDirty = false;
            }

            if (_ratesDirty)
            {
                _rates.SetData(_rateStaging);
                _ratesDirty = false;
            }

            Record(steps);
            Graphics.ExecuteCommandBuffer(_commands);
        }

        public void SetBackgroundLevel(int animal, float level) => _backgroundLevels[animal] = Mathf.Max(0f, level);

        public int DriveSlot(int cell) => _slots[cell].x;

        public int MonitorSlot(int cell) => _slots[cell].y;

        public void SetRate(int animal, int slot, float hertz)
        {
            var index = animal * _drives + slot;
            if (Mathf.Approximately(_rateStaging[index], hertz)) return;
            _rateStaging[index] = hertz;
            _ratesDirty = true;
        }

        // Gives a non-sensory cell a drive slot so it can be stimulated; returns -1 when the reserve is used up.
        public int EnsureDriveSlot(int cell)
        {
            if (_slots[cell].x >= 0) return _slots[cell].x;
            if (_nextStimulusSlot >= _drives) return -1;
            _slots[cell].x = _nextStimulusSlot++;
            _slotsDirty = true;
            return _slots[cell].x;
        }

        public int EnsureMonitorSlot(int cell)
        {
            if (_slots[cell].y >= 0) return _slots[cell].y;
            if (_nextMonitorSlot >= _monitors) return -1;
            _slots[cell].y = _nextMonitorSlot;
            _monitorCells[_nextMonitorSlot++] = cell;
            _slotsDirty = true;
            return _slots[cell].y;
        }

        public void Dispose()
        {
            _rowStart?.Dispose();
            _edges?.Dispose();
            _cellSlots?.Dispose();
            _rates?.Dispose();
            _state?.Dispose();
            _inputRing?.Dispose();
            _spikes?.Dispose();
            _monitorCounts?.Dispose();
            _commands?.Release();
            _rowStart = _edges = _cellSlots = _rates = _state = _inputRing = _spikes = _monitorCounts = null;
            _commands = null;
            _connectome = null;
        }

        private void Initialise(IConnectome connectome, SpikingNetworkSettings settings)
        {
            _connectome = connectome;
            _settings = settings;
            _cells = connectome.CellCount;
            var animals = Mathf.Min(_config.GpuCapacity, MaxAnimals);
            _instances = new IGpuBrainInstance[animals];
            var dt = _config.GpuTimeStep;
            _delaySteps = Mathf.Max(1, Mathf.RoundToInt(settings.SynapticDelay / dt));
            _refractorySteps = Mathf.Max(1, Mathf.RoundToInt(settings.RefractoryPeriod / dt));
            _ring = _delaySteps + 1;
            _window = Mathf.Min(_delaySteps, MaxWindow);
            // The step number seeds the noise; starting somewhere new each session keeps runs from repeating each other.
            _firstStep = _step = Environment.TickCount & 0xFFFFF;

            _slots = new Vector2Int[_cells];
            for (var i = 0; i < _cells; i++) _slots[i] = new Vector2Int(-1, -1);
            var monitored = new List<int>();
            foreach (var group in connectome.Groups)
            {
                if (StartsWithAny(group.Key, _sensoryPrefixes)) foreach (var cell in group.Value) if (_slots[cell].x < 0) _slots[cell].x = _sensorySlots++;
                if (StartsWithAny(group.Key, _monitorPrefixes)) foreach (var cell in group.Value) if (_slots[cell].y < 0) { _slots[cell].y = monitored.Count; monitored.Add(cell); }
            }

            _nextStimulusSlot = _sensorySlots;
            _drives = _sensorySlots + StimulusSlots;
            _baseMonitors = monitored.Count;
            _monitors = _baseMonitors + UserMonitorSlots;
            _nextMonitorSlot = _baseMonitors;
            _monitorCells = new int[_monitors];
            for (var i = 0; i < monitored.Count; i++) _monitorCells[i] = monitored[i];
            _rateStaging = new float[animals * _drives];

            // The connections go to the graphics card and stay only there: a connectome that can hand them over does,
            // and they are packed where they lie instead of in a second copy.
            int[] rowStart, edges, weights;
            if (connectome is ISynapseHandover wiring)
            {
                wiring.TakeChemical(out rowStart, out edges, out weights);
            }
            else
            {
                rowStart = connectome.Chemical.RowStart;
                edges = (int[])connectome.Chemical.Targets.Clone();
                weights = connectome.Chemical.Weights;
            }

            // Each connection as the shader reads it: its signed count of synapses above the cell it ends on.
            for (var k = 0; k < edges.Length; k++)
                edges[k] = (int)(((uint)Mathf.Clamp(weights[k], -MaxSynapseCount, MaxSynapseCount) << 18) | (uint)edges[k]);

            _rowStart = Buffer(rowStart.Length, sizeof(uint));
            _rowStart.SetData(rowStart);
            _edges = Buffer(edges.Length, sizeof(uint));
            _edges.SetData(edges);
            _cellSlots = Buffer(_cells, sizeof(int) * 2);
            _cellSlots.SetData(_slots);
            _rates = Buffer(_rateStaging.Length, sizeof(float));
            _rates.SetData(_rateStaging);
            _state = Buffer(animals * _cells, sizeof(float) * 4);
            _inputRing = Buffer(animals * _ring * _cells, sizeof(int));
            _spikes = Buffer(SpikeListStart + 2 * _config.SpikeCapacity, sizeof(uint));
            _monitorCounts = Buffer(animals * _monitors, sizeof(uint));
            _spikes.SetData(new uint[SpikeListStart]);
            _monitorCounts.SetData(new uint[animals * _monitors]);
            ClearBuffer(_state, animals * _cells * 4);
            ClearBuffer(_inputRing, animals * _ring * _cells);

            var shader = _config.SpikingBrain;
            _integrate = shader.FindKernel("Integrate");
            _propagate = shader.FindKernel("Propagate");
            _clear = shader.FindKernel("ClearMonitors");
            _commands = new CommandBuffer { name = "Whole-brain spiking network" };
        }

        private void Record(int steps)
        {
            var shader = _config.SpikingBrain;
            var animals = _instances.Length;
            var dt = _config.GpuTimeStep;
            var cmd = _commands;
            cmd.Clear();
            cmd.SetComputeIntParam(shader, CellsId, _cells);
            cmd.SetComputeIntParam(shader, AnimalsId, animals);
            cmd.SetComputeIntParam(shader, ActiveMaskId, (int)ActiveMask());
            cmd.SetComputeIntParam(shader, DrivesId, _drives);
            cmd.SetComputeIntParam(shader, MonitorsId, _monitors);
            cmd.SetComputeIntParam(shader, RingId, _ring);
            cmd.SetComputeIntParam(shader, SpikeCapacityId, _config.SpikeCapacity);
            cmd.SetComputeIntParam(shader, GroupsId, _config.PropagateGroups);
            cmd.SetComputeIntParam(shader, ReceptorSlotsId, _sensorySlots);
            cmd.SetComputeFloatParam(shader, DtId, dt);
            cmd.SetComputeFloatParam(shader, SynapticDecayId, Mathf.Exp(-dt / _settings.SynapticTimeConstant));
            cmd.SetComputeFloatParam(shader, MembraneDecayId, Mathf.Exp(-dt / _settings.MembraneTimeConstant));
            cmd.SetComputeFloatParam(shader, NoiseChanceId, _settings.BackgroundRate * dt);
            for (var animal = 0; animal < MaxAnimals; animal++) _noiseWeights[animal / 4][animal % 4] = _settings.BackgroundWeight * _backgroundLevels[animal];
            cmd.SetComputeVectorArrayParam(shader, NoiseWeightsId, _noiseWeights);
            cmd.SetComputeFloatParam(shader, CrossId, _settings.SynapticTimeConstant / (_settings.SynapticTimeConstant - _settings.MembraneTimeConstant));
            cmd.SetComputeFloatParam(shader, ThresholdId, _settings.Threshold - _settings.RestingPotential);
            cmd.SetComputeFloatParam(shader, ResetId, _settings.ResetPotential - _settings.RestingPotential);
            cmd.SetComputeFloatParam(shader, WeightPerSynapseId, _settings.WeightPerUnit);
            cmd.SetComputeFloatParam(shader, PoissonWeightId, _settings.PoissonEventWeight);
            cmd.SetComputeFloatParam(shader, RefractoryStepsId, _refractorySteps);
            cmd.SetComputeFloatParam(shader, CalciumDecayId, Mathf.Exp(-dt / 0.4f));
            cmd.SetComputeFloatParam(shader, CalciumPerSpikeId, 0.3f);
            cmd.SetComputeFloatParam(shader, AdaptationDecayId, Mathf.Exp(-dt / _settings.AdaptationTimeConstant));
            cmd.SetComputeFloatParam(shader, AdaptationPerSpikeId, _settings.AdaptationIncrement);
            cmd.SetComputeFloatParam(shader, AdaptationLeakId, 1f - Mathf.Exp(-dt / _settings.MembraneTimeConstant));

            cmd.SetComputeBufferParam(shader, _integrate, CellSlotsId, _cellSlots);
            cmd.SetComputeBufferParam(shader, _integrate, RatesId, _rates);
            cmd.SetComputeBufferParam(shader, _integrate, StateId, _state);
            cmd.SetComputeBufferParam(shader, _integrate, InputRingId, _inputRing);
            cmd.SetComputeBufferParam(shader, _integrate, SpikesId, _spikes);
            cmd.SetComputeBufferParam(shader, _integrate, MonitorCountsId, _monitorCounts);
            cmd.SetComputeBufferParam(shader, _propagate, RowStartId, _rowStart);
            cmd.SetComputeBufferParam(shader, _propagate, EdgesId, _edges);
            cmd.SetComputeBufferParam(shader, _propagate, SpikesId, _spikes);
            cmd.SetComputeBufferParam(shader, _propagate, InputRingId, _inputRing);
            cmd.SetComputeBufferParam(shader, _clear, MonitorCountsId, _monitorCounts);

            var integrateGroups = Mathf.CeilToInt(ActiveCount() * (long)_cells / (float)GroupSize);
            var remaining = steps;
            while (remaining > 0)
            {
                var window = Mathf.Min(remaining, _window);
                cmd.SetComputeIntParam(shader, StepId, (int)(_step & 0x7FFFFFFF));
                cmd.SetComputeIntParam(shader, ParityId, _parity);
                cmd.SetComputeIntParam(shader, ReadSlotId, (int)(_step % _ring));
                cmd.SetComputeIntParam(shader, WriteSlotId, (int)((_step + _delaySteps) % _ring));
                cmd.SetComputeIntParam(shader, WindowId, window);
                cmd.DispatchCompute(shader, _integrate, integrateGroups, 1, 1);
                cmd.DispatchCompute(shader, _propagate, _config.PropagateGroups, 1, 1);
                _parity = 1 - _parity;
                _step += window;
                remaining -= window;
            }

            _frameDuration = steps * dt;
            _readbackDurations.Enqueue(_frameDuration);
            cmd.RequestAsyncReadback(_monitorCounts, _onMonitorsRead);
            cmd.DispatchCompute(shader, _clear, Mathf.CeilToInt(animals * _monitors / (float)GroupSize), 1, 1);
        }

        private void OnMonitorsRead(AsyncGPUReadbackRequest request)
        {
            var duration = _readbackDurations.Count > 0 ? _readbackDurations.Dequeue() : _frameDuration;
            if (request.hasError || _instances == null) return;
            var counts = request.GetData<uint>();
            for (var animal = 0; animal < _instances.Length; animal++)
            {
                var instance = _instances[animal];
                if (instance == null) continue;
                instance.ReceiveCounts(counts, animal * _monitors, _monitorCells, _nextMonitorSlot, duration);
            }
        }

        private uint ActiveMask()
        {
            var mask = 0u;
            if (_instances == null) return mask;
            for (var i = 0; i < _instances.Length; i++) if (_instances[i] != null) mask |= 1u << i;
            return mask;
        }

        private int ActiveCount()
        {
            var count = 0;
            for (var i = 0; i < _instances.Length; i++) if (_instances[i] != null) count++;
            return count;
        }

        private void ResetAnimal(int animal)
        {
            var zeros = new NativeArray<Vector4>(_cells, Allocator.Persistent);
            _state.SetData(zeros, 0, animal * _cells, _cells);
            zeros.Dispose();
            var ring = new NativeArray<int>(_ring * _cells, Allocator.Persistent);
            _inputRing.SetData(ring, 0, animal * _ring * _cells, _ring * _cells);
            ring.Dispose();
            Array.Clear(_rateStaging, animal * _drives, _drives);
            _ratesDirty = true;
        }

        private static void ClearBuffer(GraphicsBuffer buffer, int words)
        {
            var zeros = new NativeArray<int>(words, Allocator.Persistent);
            buffer.SetData(zeros);
            zeros.Dispose();
        }

        private static GraphicsBuffer Buffer(int count, int stride) => new GraphicsBuffer(GraphicsBuffer.Target.Structured, Mathf.Max(1, count), stride);

        private static bool StartsWithAny(string text, string[] prefixes)
        {
            foreach (var p in prefixes) if (text.StartsWith(p, StringComparison.Ordinal)) return true;
            return false;
        }
    }
}
