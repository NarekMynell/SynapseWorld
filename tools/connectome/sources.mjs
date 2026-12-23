// Every external dataset, where it comes from and how it must be credited.
const GH = 'https://raw.githubusercontent.com';
const JEKELY = `${GH}/JekelyLab/Platynereis_3D_connectome_2024/main`;
const MALE_CNS = 'https://storage.googleapis.com/flyem-male-cns/v1.0/connectome-data/flat-connectome';

export const SOURCES = [
  // Caenorhabditis elegans
  { file: 'celegans/herm_full_edgelist.csv', url: `${GH}/openworm/ConnectomeToolbox/main/cect/data/herm_full_edgelist.csv`,
    credit: 'Cook et al. (2019) Nature 571:63-71, via OpenWorm ConnectomeToolbox (MIT)' },
  { file: 'celegans/SI5_adjacency_2020.xlsx', url: `${GH}/openworm/ConnectomeToolbox/main/cect/data/SI%205%20Connectome%20adjacency%20matrices%2C%20corrected%20July%202020.xlsx`,
    credit: 'Cook et al. (2019) Nature 571:63-71, adjacency matrices of both sexes, via OpenWorm ConnectomeToolbox (MIT)' },
  { file: 'celegans/Bentley_et_al_2016_expression.csv', url: `${GH}/openworm/c302/master/c302/data/Bentley_et_al_2016_expression.csv`,
    credit: 'Bentley et al. (2016) PLoS Comput Biol 12:e1005283, via OpenWorm c302 (MIT)' },
  { file: 'celegans/CElegansNeuronTables.xls', url: `${GH}/openworm/ConnectomeToolbox/main/cect/data/CElegansNeuronTables.xls`,
    credit: 'Varshney et al. (2011) PLoS Comput Biol 7:e1001066, via OpenWorm ConnectomeToolbox (MIT)' },
  { file: 'celegans/c302_A_Full.net.nml', url: `${GH}/openworm/c302/master/examples/c302_A_Full.net.nml`,
    credit: 'OpenWorm c302 cell positions (Gleeson et al. 2018, Phil Trans R Soc B 373:20170379) (MIT)' },

  // Drosophila melanogaster (FlyWire FAFB v783)
  { file: 'drosophila/Connectivity_783.parquet', url: `${GH}/philshiu/Drosophila_brain_model/main/Connectivity_783.parquet`,
    credit: 'Dorkenwald et al. (2024) Nature 634:124-138; Shiu et al. (2024) Nature 634:210-219 (model, MIT)' },
  { file: 'drosophila/Completeness_783.csv', url: `${GH}/philshiu/Drosophila_brain_model/main/Completeness_783.csv`,
    credit: 'Shiu et al. (2024) Nature 634:210-219 (MIT)' },
  { file: 'drosophila/neuron_annotations.tsv', url: `${GH}/flyconnectome/flywire_annotations/main/supplemental_files/Supplemental_file1_neuron_annotations.tsv`,
    credit: 'Schlegel et al. (2024) Nature 634:139-152; Matsliah et al. (2024) Nature 634:166-180; Dorkenwald et al. (2024)' },

  // Drosophila melanogaster male (male CNS v1.0)
  { file: 'drosophila-male/body-annotations-male-cns-v1.0-minconf-0.5.feather', url: `${MALE_CNS}/body-annotations-male-cns-v1.0-minconf-0.5.feather`,
    credit: 'Berg et al. (2026) Cell 189:5504-5526, male CNS connectome v1.0, cell annotations (CC BY 4.0)' },
  { file: 'drosophila-male/body-neurotransmitters-male-cns-v1.0.feather', url: `${MALE_CNS}/body-neurotransmitters-male-cns-v1.0.feather`,
    credit: 'Berg et al. (2026) Cell 189:5504-5526, transmitter predictions after Eckstein et al. (2024) (CC BY 4.0)' },
  { file: 'drosophila-male/connectome-weights-male-cns-v1.0-minconf-0.5-traced-only.feather',
    url: `${MALE_CNS}/connectome-weights-male-cns-v1.0-minconf-0.5-traced-only.feather`,
    credit: 'Berg et al. (2026) Cell 189:5504-5526, synapse counts between traced neurons (CC BY 4.0)' },

  // Ciona intestinalis larva
  { file: 'ciona/connectome_matrix.xlsx', url: 'https://cdn.elifesciences.org/articles/16962/elife-16962-fig16-data1-v1.xlsx',
    credit: 'Ryan, Lu & Meinertzhagen (2016) eLife 5:e16962 (CC BY 4.0)' },
  { file: 'ciona/neuron_summary.xlsx', url: 'https://cdn.elifesciences.org/articles/16962/elife-16962-fig3-data1-v1.xlsx',
    credit: 'Ryan, Lu & Meinertzhagen (2016) eLife 5:e16962 (CC BY 4.0)' },
  { file: 'ciona/cell_types.xlsx', url: 'https://cdn.elifesciences.org/articles/16962/elife-16962-fig1-data1-v1.xlsx',
    credit: 'Ryan, Lu & Meinertzhagen (2016) eLife 5:e16962 (CC BY 4.0)' },

  // Platynereis dumerilii 3-day larva
  { file: 'platynereis/full_connectome_adjacency_matrix.csv', url: `${JEKELY}/data/full_connectome_adjacency_matrix.csv`,
    credit: 'Verasztó et al. (2025) eLife, whole-body connectome of the Platynereis larva (CC BY 4.0; repository GPL-3.0)' },
  { file: 'platynereis/neuronal_celltypes_table.csv', url: `${JEKELY}/data/neuronal_celltypes_table.csv`,
    credit: 'Verasztó et al. (2025) eLife' },
  { file: 'platynereis/connectome_skids.csv', url: `${JEKELY}/data/connectome_skids.csv`, credit: 'Verasztó et al. (2025) eLife' },
  { file: 'platynereis/connectome_SN_skids.csv', url: `${JEKELY}/data/connectome_SN_skids.csv`, credit: 'Verasztó et al. (2025) eLife' },
  { file: 'platynereis/connectome_IN_skids.csv', url: `${JEKELY}/data/connectome_IN_skids.csv`, credit: 'Verasztó et al. (2025) eLife' },
  { file: 'platynereis/connectome_MN_skids.csv', url: `${JEKELY}/data/connectome_MN_skids.csv`, credit: 'Verasztó et al. (2025) eLife' },
];
