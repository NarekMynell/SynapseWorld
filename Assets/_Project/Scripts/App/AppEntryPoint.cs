using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using MessagePipe;
using SynapseWorld.Habitat;
using SynapseWorld.Interaction;
using SynapseWorld.Interaction.Messages;
using SynapseWorld.Organisms;
using SynapseWorld.UI.Messages;
using UnityEngine;
using VContainer.Unity;

namespace SynapseWorld.App
{
    // Builds the habitat, then brings in the starting population: small connectomes first, the 46 MB fly brain last,
    // so the scene comes alive while the largest download continues.
    internal sealed class AppEntryPoint : IAsyncStartable
    {
        private readonly AppConfig _config;
        private readonly IHabitatBuilder _habitat;
        private readonly IOrganismSpawner _spawner;
        private readonly IViewport _viewport;
        private readonly IPipelineWarmup _pipelines;
        private readonly IPublisher<StartupProgressed> _progress;
        private readonly IPublisher<NoticeRaised> _notices;

        public AppEntryPoint(AppConfig config, IHabitatBuilder habitat, IOrganismSpawner spawner, IViewport viewport, IPipelineWarmup pipelines,
            IPublisher<StartupProgressed> progress, IPublisher<NoticeRaised> notices)
        {
            _config = config;
            _habitat = habitat;
            _spawner = spawner;
            _viewport = viewport;
            _pipelines = pipelines;
            _progress = progress;
            _notices = notices;
        }

        public async UniTask StartAsync(CancellationToken cancellation)
        {
            // Asked for a frame rate, a player in a browser runs by a timer. That suits the building of the tank: while the
            // browser makes pipelines it shows no frame, and a player that waited for one would stand still. From then
            // on the display paces it, against which a timer drifts and drops frames.
            Application.targetFrameRate = _config.TargetFrameRate;
            await OpenAsync(cancellation);
            if (Application.platform == RuntimePlatform.WebGLPlayer) Application.targetFrameRate = -1;
            _progress.Publish(new StartupProgressed(0.6f, "Loading connectomes"));

            var random = new System.Random(7);
            var groups = _config.Starters;
            for (var g = 0; g < groups.Length; g++)
            {
                var group = groups[g];
                if (group.Species == null) continue;
                _progress.Publish(new StartupProgressed(0.6f + 0.4f * g / Mathf.Max(1, groups.Length), $"Wiring {group.Species.ScientificName}"));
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

                if (g == 0) _progress.Publish(new StartupProgressed(1f, "Ready"));
            }

            _progress.Publish(new StartupProgressed(1f, "Ready"));
        }

        // Nobody sees the tank before it stands: until then it is not drawn, which would take longer than building it.
        private async UniTask OpenAsync(CancellationToken cancellation)
        {
            _viewport.Shown = false;
            try
            {
                var pipelines = _pipelines.MakeAsync(cancellation);
                await _habitat.BuildAsync(Progress.Create<float>(share => _progress.Publish(new StartupProgressed(Mathf.Lerp(0.1f, 0.6f, share), "Building the habitat"))), cancellation);
                await pipelines;
            }
            finally
            {
                _viewport.Shown = true;
            }
        }
    }
}
