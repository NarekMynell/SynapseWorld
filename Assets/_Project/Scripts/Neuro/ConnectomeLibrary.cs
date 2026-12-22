using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Neuro.Logic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace SynapseWorld.Neuro
{
    internal sealed class ConnectomeLibrary : IConnectomeLibrary
    {
        // A file is read this long in a frame, in steps of so many connections.
        private const double SecondsAtOnce = 0.006;
        private const int ConnectionsAtOnce = 100000;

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
            // A browser that keeps the file is to ask whether it is still the same: no animal runs on an older wiring.
            request.SetRequestHeader("Cache-Control", "max-age=0");
            await request.SendWebRequest().ToUniTask(progress, cancellationToken: cancellationToken);
            if (request.result != UnityWebRequest.Result.Success) throw new IOException($"Could not load connectome '{file}': {request.error}");
            // Read where it was downloaded to, without a copy: the memory of a browser's page grows for it and never shrinks.
            var data = request.downloadHandler.nativeData;
            var reading = _factory.Begin();
            IConnectome connectome;
            while ((connectome = ReadOn(reading, data)) == null) await UniTask.Yield(cancellationToken);
            progress?.Report(1f);
            return connectome;
        }

        private static IConnectome ReadOn(IConnectomeReading reading, NativeArray<byte>.ReadOnly data)
        {
            var enough = Time.realtimeSinceStartupAsDouble + SecondsAtOnce;
            IConnectome connectome;
            do connectome = reading.Advance(data.AsReadOnlySpan(), ConnectionsAtOnce);
            while (connectome == null && Time.realtimeSinceStartupAsDouble < enough);
            return connectome;
        }
    }
}
