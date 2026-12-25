using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface_ver2.src.model_store.model_objects
{
    public class PlanarGraphStore
    {
        public Dictionary<int, NodeDataStore> NodeDatas { get; set; } = new Dictionary<int, NodeDataStore>();

        public Dictionary<int, HalfEdgeStore> HalfEdgeDatas { get; set; } = new Dictionary<int, HalfEdgeStore>();

        public Dictionary<int, RegionStore> RegionDatas { get; set; } = new Dictionary<int, RegionStore>();

        public Dictionary<int, PrimitiveDataStore> PrimitiveDatas { get; set; } = new Dictionary<int, PrimitiveDataStore>();

        public PlanarGraphStore(List<PrimitiveDataStore> t_primitivedatas)
        {
            // Initialize the PlanarGraphStore with the provided primitive data
            foreach (var primitive in t_primitivedatas)
            {
                PrimitiveDatas[primitive.PId] = primitive;
            }


            // Create half-edges for each primitive and store them in HalfEdgeDatas





        }



    }
}
