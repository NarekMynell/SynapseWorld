using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using SynapseWorld.Core.Proofs;

namespace SynapseWorld.Core.Editor.UiChecks
{
    // The token check for UI Toolkit: radii, text sizes and faces come from USS variables in one file, so a literal value
    // anywhere else is off the scale. Declarations are found anywhere in a line, since one-line rules are common in USS.
    // It reads only the files; layout and legibility are judged from screenshots.
    public static class UssTokenAudit
    {
        private static readonly Regex Literal = new Regex(@"(?<![-\w])(border(-top|-bottom)?(-left|-right)?-radius|font-size|-unity-font(-definition)?)\s*:(?!\s*var\()[^;}]+", RegexOptions.IgnoreCase);

        // tokensFile: the one file that may hold the values. receiptName, such as "main", writes docs/proofs/ui-<name>.txt.
        public static IReadOnlyList<string> Run(string folder, string tokensFile, string receiptName = null)
        {
            var findings = new List<string>();
            var files = Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "*.uss", SearchOption.AllDirectories).ToList() : new List<string>();
            if (files.Count == 0) findings.Add($"no USS files under {folder}: nothing was audited");
            var audited = files.Where(f => Path.GetFileName(f) != Path.GetFileName(tokensFile)).ToList();
            if (files.Count > 0 && audited.Count == 0) findings.Add($"only the tokens file is under {folder}: nothing was audited");
            foreach (var file in audited)
                findings.AddRange(ScanFile(file, File.ReadLines(file)));

            var summary = $"files audited: {audited.Count}, tokens file: {tokensFile}";
            if (receiptName != null) ProofReceipt.Write("ui-" + receiptName, findings.Count == 0, string.Join("\n", findings.Prepend(summary)));
            return findings;
        }

        internal static IEnumerable<string> ScanFile(string path, IEnumerable<string> lines)
        {
            var number = 0;
            foreach (var line in lines)
            {
                number++;
                foreach (Match match in Literal.Matches(line))
                    yield return $"{path}:{number}: a literal value instead of a token: {match.Value.Trim()}";
            }
        }
    }
}
