using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface_ver2.src.model_store.model_objects
{
    public class RegionStore
    {
        public int RegionId { get; private set; } = -1;  // unique identifier for the region


        // Boundary: ordered CCW outer ring, and zero or more CW inner rings (holes)
        // CCW rings of HalfEdgeIds are outer boundaries, CW rings of HalfEdgeIds are holes.
        public List<int> OuterRingHalfEdgeIds { get; private set; } = new List<int>();

        // CW rings of HalfEdgeIds are holes (inner boundaries).
        public List<List<int>> InnerRingHalfEdgeIds { get; set; } = new List<List<int>>();


        public int ParentRegionId { get; set; } = -1;  // -1 means no parent region (top-level region)

        public List<int> ChildRegionIds { get; set; } = new List<int>();  // list of child region IDs (holes)

        public RegionStore(int regionId, List<int> outerRingHalfEdgeIds)
        {
            // Initialize properties with default values
            RegionId = regionId;
            OuterRingHalfEdgeIds = outerRingHalfEdgeIds;

            // Initialize InnerRingHalfEdgeIds, ParentRegionId and ChildRegionIds as an empty list
            InnerRingHalfEdgeIds = new List<List<int>>();
            ParentRegionId = -1;
            ChildRegionIds = new List<int>();
        }






    }
}
