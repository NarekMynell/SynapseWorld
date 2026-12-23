using System.Collections.Generic;
using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Organisms.Core
{
    internal static class CellGroups
    {
        public static int[] Named(IConnectome connectome, params string[] names)
        {
            var cells = new List<int>();
            var table = connectome.Cells.Names;
            foreach (var name in names)
            {
                var index = System.Array.IndexOf(table, name);
                if (index >= 0) cells.Add(index);
            }

            return cells.ToArray();
        }

        // The cells of the named types.
        public static int[] OfType(IConnectome connectome, params string[] types)
        {
            var cells = new List<int>();
            var table = connectome.Cells;
            for (var cell = 0; cell < table.Count; cell++)
            {
                if (System.Array.IndexOf(types, table.TypeOf(cell)) >= 0) cells.Add(cell);
            }

            return cells.ToArray();
        }

        public static int[] OrEmpty(IConnectome connectome, string group) => connectome.TryGroup(group, out var cells) ? cells : System.Array.Empty<int>();

        public static float MeanOutput(INeuralReadout readout, int[] cells)
        {
            if (cells.Length == 0) return 0f;
            var sum = 0f;
            for (var i = 0; i < cells.Length; i++) sum += readout.Output(cells[i]);
            return sum / cells.Length;
        }

        public static float MeanActivity(INeuralReadout readout, int[] cells)
        {
            if (cells.Length == 0) return 0f;
            var sum = 0f;
            for (var i = 0; i < cells.Length; i++) sum += readout.Activity(cells[i]);
            return sum / cells.Length;
        }
    }
}
