using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using MessagePipe;
using SynapseWorld.Habitat;
using SynapseWorld.Interaction;
using SynapseWorld.Interaction.Messages;
using SynapseWorld.Neuro;
using SynapseWorld.Organisms;
using SynapseWorld.UI.Messages;
using UnityEngine;
using VContainer.Unity;

namespace SynapseWorld.App
{
    // Builds the habitat and brings in the starting population: small connectomes first, the 46 MB fly brain last, so
    // that on a slow line the scene comes alive while the largest download continues.
    internal sealed class AppEntryPoint : IAsyncStartable
    {
        // The share of the wait that has passed when the page has the player, and the most shown before the tank is.
        private const float Loaded = 0.1f;
        private const float Standing = 0.98f;

        private readonly AppConfig _config;
        private readonly IHabitatBuilder _habitat;
        private readonly IConnectomeLibrary _connectomes;
        private readonly IOrganismSpawner _spawner;
        private readonly IViewport _viewport;
        private readonly IPipelineWarmup _pipelines;
        private readonly IPublisher<StartupProgressed> _progress;
        private readonly IPublisher<NoticeRaised> _notices;
        private float _made, _built;
        private string _stage = "Building the habitat";

        public AppEntryPoint(AppConfig config, IHabitatBuilder habitat, IConnectomeLibrary connectomes, IOrganismSpawner spawner, IViewport viewport,
            IPipelineWarmup pipelines, IPublisher<StartupProgressed> progress, IPublisher<NoticeRaised> notices)
        {
            _config = config;
            _habitat = habitat;
            _connectomes = connectomes;
            _spawner = spawner;
            _viewport = viewport;
            _pipelines = pipelines;
            _progress = progress;
            _notices = notices;
        }

        // Nobody sees the tank before it stands: until then it is not drawn, which would take longer than building it.
        // The animals come in behind the panel as well, as far as their connectomes are there by then.
        public async UniTask StartAsync(CancellationToken cancellation)
        {
            // In a browser the display sets the pace.
            if (Application.platform != RuntimePlatform.WebGLPlayer) Application.targetFrameRate = _config.TargetFrameRate;
            foreach (var starter in _config.Starters)
                if (starter.Species != null) FetchAsync(starter.Species.ConnectomeFile, cancellation).Forget();

            UniTask animals;
            _viewport.Shown = false;
            try
            {
                var pipelines = _pipelines.MakeAsync(Progress.Create<float>(share =>
                {
                    _made = share;
                    Report();
                }), cancellation);
                await _habitat.BuildAsync(Progress.Create<float>(share =>
                {
                    _built = share;
                    Report();
                }), cancellation);
                animals = PopulateAsync(cancellation);
                await pipelines;
            }
            finally
            {
                _viewport.Shown = true;
            }

            _progress.Publish(new StartupProgressed(1f, "Ready"));
            await animals;
        }

        // Asked for ahead, while the tank is built. A failure is told when the animal comes and asks again.
        private async UniTaskVoid FetchAsync(string connectome, CancellationToken cancellation)
        {
            try
            {
                await _connectomes.LoadAsync(connectome, null, cancellation);
            }
            catch (Exception)
            {
            }
        }

        private async UniTask PopulateAsync(CancellationToken cancellation)
        {
            var random = new System.Random(7);
            foreach (var group in _config.Starters)
            {
                if (group.Species == null) continue;
                _stage = $"Wiring {group.Species.ScientificName}";
                Report();
                for (var i = 0; i < group.Count; i++)
                {
                    // Some spots are taken or unsuitable: try others, so every species starts with its animals.
                    var placed = Vector3.zero;
                    var found = false;
                    for (var attempt = 0; attempt < 24 && !found; attempt++)
                    {
                        var angle = (float)(random.NextDouble() * Math.PI * 2.0);
                        var distance = (float)Math.Sqrt(random.NextDouble()) * group.Radius * (1f + attempt * 0.15f);
                        var point = group.Centre + new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                        found = _spawner.TryPlace(group.Species, point, out placed);
                    }

                    if (!found) continue;
                    try
                    {
                        await _spawner.SpawnAsync(group.Species, placed, null, null, cancellation);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception exception)
                    {
                        _notices.Publish(new NoticeRaised(exception.Message, true));
                        Debug.LogWarning(exception.Message);
                        break;
                    }
                }

                // Each species in a frame of its own.
                await UniTask.Yield(cancellation);
            }

            _stage = "Preparing the view";
            Report();
        }

        // The tank and the pipelines are made side by side, and the wait lasts as long as the slower of them.
        private void Report() => _progress.Publish(new StartupProgressed(Mathf.Lerp(Loaded, Standing, Mathf.Min(_made, _built)), _stage));
    }
}
