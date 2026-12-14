namespace SynapseWorld.Habitat
{
    // What a gustatory or contact chemoreceptor touching the substrate meets. Concentrations in mM; bacteria and
    // moisture as fractions 0..1; hardness 0 (liquid) .. 1 (rock).
    public readonly struct ContactTaste
    {
        public ContactTaste(float sugar, float salt, float bitter, float water, float acid, float bacteria, float moisture, float hardness)
        {
            Sugar = sugar;
            Salt = salt;
            Bitter = bitter;
            Water = water;
            Acid = acid;
            Bacteria = bacteria;
            Moisture = moisture;
            Hardness = hardness;
        }

        public float Sugar { get; }

        public float Salt { get; }

        public float Bitter { get; }

        public float Water { get; }

        public float Acid { get; }

        public float Bacteria { get; }

        public float Moisture { get; }

        public float Hardness { get; }
    }
}
