using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using MessagePipe;
using SynapseWorld.Habitat;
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
        private readonly IPublisher<StartupProgressed> _progress;
        private readonly IPublisher<NoticeRaised> _notices;

        public AppEntryPoint(AppConfig config, IHabitatBuilder habitat, IOrganismSpawner spawner, IPublisher<StartupProgressed> progress,
            IPublisher<NoticeRaised> notices)
        {
            _config = config;
            _habitat = habitat;
            _spawner = spawner;
            _progress = progress;
            _notices = notices;
        }

        public async UniTask StartAsync(CancellationToken cancellation)
        {
            // A browser paces frames by its own display; a frame rate asked for here would move the player loop to a
            // timer that drifts against the display and drops frames.
            Application.targetFrameRate = Application.platform == RuntimePlatform.WebGLPlayer ? -1 : _config.TargetFrameRate;
            _progress.Publish(new StartupProgressed(0.1f, "Building the habitat"));
            await _habitat.BuildAsync(cancellation);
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
    }
}
