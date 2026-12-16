using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Neuro.Logic;
using UnityEngine;
using UnityEngine.Networking;

namespace SynapseWorld.Neuro
{
    internal sealed class ConnectomeLibrary : IConnectomeLibrary
    {
        private readonly IConnectomeFactory _factory;
        // A completion source, because several animals may wait for the same file at once.
        private readonly Dictionary<string, UniTaskCompletionSource<IConnectome>> _loads = new Dictionary<string, UniTaskCompletionSource<IConnectome>>();

        public ConnectomeLibrary(IConnectomeFactory factory) => _factory = factory;

        public UniTask<IConnectome> LoadAsync(string file, IProgress<float> progress, CancellationToken cancellationToken)
        {
            if (_loads.TryGetValue(file, out var pending)) return pending.Task;
            var load = new UniTaskCompletionSource<IConnectome>();
            _loads[file] = load;
            FillAsync(load, file, progress, cancellationToken).Forget();
            return load.Task;
        }

        // A load that fails is forgotten, so that the next animal tries again.
        private async UniTaskVoid FillAsync(UniTaskCompletionSource<IConnectome> load, string file, IProgress<float> progress, CancellationToken cancellationToken)
        {
            try
            {
                load.TrySetResult(await DownloadAsync(file, progress, cancellationToken));
            }
            catch (OperationCanceledException canceled)
            {
                _loads.Remove(file);
                load.TrySetCanceled(canceled.CancellationToken);
            }
            catch (Exception failure)
            {
                _loads.Remove(file);
                load.TrySetException(failure);
            }
        }

        private async UniTask<IConnectome> DownloadAsync(string file, IProgress<float> progress, CancellationToken cancellationToken)
        {
            var url = Path.Combine(Application.streamingAssetsPath, "Connectomes", file + ".cnx").Replace('\\', '/');
            if (!url.Contains("://")) url = "file://" + url;
            using var request = UnityWebRequest.Get(url);
            await request.SendWebRequest().ToUniTask(progress, cancellationToken: cancellationToken);
            if (request.result != UnityWebRequest.Result.Success) throw new IOException($"Could not load connectome '{file}': {request.error}");
            var connectome = _factory.Create(request.downloadHandler.data);
            progress?.Report(1f);
            return connectome;
        }
    }
}
