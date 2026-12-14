using System;

namespace SynapseWorld.Neuro.Logic
{
    internal static class DenseSolver
    {
        // Solves A x = b in place by Gaussian elimination with partial pivoting. A is row-major n x n.
        public static double[] Solve(double[] a, double[] b, int n)
        {
            for (var col = 0; col < n; col++)
            {
                var pivot = col;
                for (var r = col + 1; r < n; r++)
                {
                    if (Math.Abs(a[r * n + col]) > Math.Abs(a[pivot * n + col])) pivot = r;
                }

                if (Math.Abs(a[pivot * n + col]) < 1e-12) throw new InvalidOperationException("Singular conductance matrix.");
                if (pivot != col)
                {
                    for (var c = 0; c < n; c++) (a[col * n + c], a[pivot * n + c]) = (a[pivot * n + c], a[col * n + c]);
                    (b[col], b[pivot]) = (b[pivot], b[col]);
                }

                for (var r = col + 1; r < n; r++)
                {
                    var factor = a[r * n + col] / a[col * n + col];
                    if (factor == 0) continue;
                    for (var c = col; c < n; c++) a[r * n + c] -= factor * a[col * n + c];
                    b[r] -= factor * b[col];
                }
            }

            var x = new double[n];
            for (var r = n - 1; r >= 0; r--)
            {
                var sum = b[r];
                for (var c = r + 1; c < n; c++) sum -= a[r * n + c] * x[c];
                x[r] = sum / a[r * n + r];
            }

            return x;
        }
    }
}
