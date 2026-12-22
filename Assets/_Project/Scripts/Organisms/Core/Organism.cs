using System;
using System.Collections.Generic;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Neuro.Display;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    internal sealed class Organism : ILivingOrganism, ITouchable, INeuralSubject, ISensorReport, IAcousticSource, INeuralDisplaySubject
    {
        private readonly Action<INeuralNetwork> _releaseNetwork;

        public Organism(int id, SpeciesDefinition species, int ordinal, INeuralNetwork network, IOrganismModel model, IOrganismView view,
            Action<INeuralNetwork> releaseNetwork)
        {
            Id = id;
            Species = species;
            Label = $"{species.CommonName} {ordinal}";
            Network = network;
            Model = model;
            View = view;
            _releaseNetwork = releaseNetwork;
        }

        public int Id { get; }

        public SpeciesDefinition Species { get; }

        public string Label { get; }

        public INeuralNetwork Network { get; }

        public IOrganismModel Model { get; }

        public IOrganismView View { get; }

        public Vector3 Position => Model.Position;

        public Quaternion Rotation => Model.Rotation;

        public float Speed => Model.Speed;

        public string Behaviour => Model.Behaviour;

        public string Stage => string.IsNullOrEmpty(Model.Stage) ? Species.Stage : Model.Stage;

        public string Condition => Model.Condition;

        public Bounds Bounds => Model.Bounds;

        public float Girth => Model.Girth;

        public float Breadth => Model.Breadth;

        public IReadOnlyList<NeuralChannel> Channels => Model.Channels;

        public INeuralDisplaySubject Display => this;

        public IReadOnlyList<SensorReading> Readings => Model.Readings;

        public float WingbeatFrequency => Model.WingbeatFrequency;

        public float Footfall => Model.Footfall;

        public INeuralReadout Readout => Network;

        public Matrix4x4 BodyToWorld => Model.BodyToWorld;

        public Bounds WorldBounds => Model.Bounds;

        public void AppendShapes(List<DrawnShape> shapes) => View.AppendShapes(shapes);

        public int Outline(Vector3[] points) => Model.Outline(points);

        public void Touch(Vector3 point, float force) => Model.Touch(point, force);

        public int Axis(Vector4[] nodes) => Model.Axis(nodes);

        public Vector3 AxisFrame => Model.AxisFrame;

        public void Dispose()
        {
            View.Dispose();
            Model.Dispose();
            _releaseNetwork(Network);
        }
    }
}
