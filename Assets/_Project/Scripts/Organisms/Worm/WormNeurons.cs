using System;
using System.Collections.Generic;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Core;

namespace SynapseWorld.Organisms.Worm
{
    // The identified neurons and muscles a worm's body writes to and reads from, by what they do.
    internal readonly struct WormNeurons
    {
        public WormNeurons(IConnectome c)
        {
            Forward = CellGroups.OrEmpty(c, "command.forward");
            Reverse = CellGroups.OrEmpty(c, "command.reverse");
            HeadDorsal = CellGroups.Named(c, "RMDDL", "RMDDR", "RMDL");
            HeadVentral = CellGroups.Named(c, "RMDVL", "RMDVR", "RMDR");
            NeckDorsal = CellGroups.Named(c, "SMDDL", "SMDDR");
            NeckVentral = CellGroups.Named(c, "SMDVL", "SMDVR");
            TouchAnterior = CellGroups.OrEmpty(c, "touch.anterior");
            TouchPosterior = CellGroups.OrEmpty(c, "touch.posterior");
            var harshCells = CellGroups.OrEmpty(c, "touch.harsh");
            var noseCells = CellGroups.OrEmpty(c, "touch.nose");
            var noxiousCells = CellGroups.OrEmpty(c, "nociception");
            Ash = Shared(noxiousCells, noseCells);
            Adl = Without(noxiousCells, noseCells);
            Flp = Shared(noseCells, harshCells);
            Pvd = Without(harshCells, noseCells);
            NoseTip = Without(Without(noseCells, noxiousCells), harshCells);
            SaltOn = CellGroups.OrEmpty(c, "salt.on");
            SaltOff = CellGroups.OrEmpty(c, "salt.off");
            Awa = CellGroups.OrEmpty(c, "odor.awa");
            Awb = CellGroups.OrEmpty(c, "odor.awb");
            Awc = CellGroups.OrEmpty(c, "odor.awc");
            Ask = CellGroups.Named(c, "ASKL", "ASKR");
            Afd = CellGroups.OrEmpty(c, "thermo.afd");
            Oxygen = CellGroups.OrEmpty(c, "oxygen");
            Co2 = CellGroups.OrEmpty(c, "co2");
            Light = CellGroups.OrEmpty(c, "light");
            FoodMechano = CellGroups.OrEmpty(c, "food.mechano");
            FoodChemo = CellGroups.OrEmpty(c, "food.chemo");
            Pharynx = CellGroups.OrEmpty(c, "feeding.pharynx");
            DorsalB = CellGroups.OrEmpty(c, "proprio.dorsal");
            VentralB = CellGroups.OrEmpty(c, "proprio.ventral");
            DorsalA = CellGroups.Named(c, "DA1", "DA2", "DA3", "DA4", "DA5", "DA6", "DA7", "DA8", "DA9");
            VentralA = CellGroups.Named(c, "VA1", "VA2", "VA3", "VA4", "VA5", "VA6", "VA7", "VA8", "VA9", "VA10", "VA11", "VA12");
            MuscleDorsal = CellGroups.OrEmpty(c, "muscle.dorsal");
            MuscleVentral = CellGroups.OrEmpty(c, "muscle.ventral");
        }

        // Command neurons of forward and backward crawling.
        public int[] Forward { get; }

        public int[] Reverse { get; }

        // Motor neurons of the head (RMD) and of the neck (SMD), by the side they bend it to.
        public int[] HeadDorsal { get; }

        public int[] HeadVentral { get; }

        public int[] NeckDorsal { get; }

        public int[] NeckVentral { get; }

        // Receptors. ASH and FLP answer more than one kind of stimulus, so each class is driven once, by its strongest.
        public int[] TouchAnterior { get; }

        public int[] TouchPosterior { get; }

        public int[] Ash { get; }

        public int[] Adl { get; }

        public int[] Flp { get; }

        public int[] Pvd { get; }

        public int[] NoseTip { get; }

        public int[] SaltOn { get; }

        public int[] SaltOff { get; }

        public int[] Awa { get; }

        public int[] Awb { get; }

        public int[] Awc { get; }

        // ASK, the pheromone neurons that also sense light.
        public int[] Ask { get; }

        public int[] Afd { get; }

        public int[] Oxygen { get; }

        public int[] Co2 { get; }

        public int[] Light { get; }

        public int[] FoodMechano { get; }

        public int[] FoodChemo { get; }

        public int[] Pharynx { get; }

        // Motor neurons of the cord: B for crawling forward, A for backward.
        public int[] DorsalB { get; }

        public int[] VentralB { get; }

        public int[] DorsalA { get; }

        public int[] VentralA { get; }

        // The body-wall muscles of the two sides.
        public int[] MuscleDorsal { get; }

        public int[] MuscleVentral { get; }

        private static int[] Shared(int[] a, int[] b)
        {
            var list = new List<int>();
            foreach (var cell in a) if (Array.IndexOf(b, cell) >= 0) list.Add(cell);
            return list.ToArray();
        }

        private static int[] Without(int[] a, int[] b)
        {
            var list = new List<int>();
            foreach (var cell in a) if (Array.IndexOf(b, cell) < 0) list.Add(cell);
            return list.ToArray();
        }
    }
}
