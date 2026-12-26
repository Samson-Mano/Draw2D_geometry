using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface_ver2.src.model_store.model_objects
{
    public class HalfEdgeStore
    {

        // Unique identifier for the half-edge
        public int HalfEdgeId { get; set; } = -1;
        public int TwinHalfEdgeId { get; set; } = -1;           // the opposite-direction half-edge on the shared edge

        public int EdgePrimitiveId { get; set; } = -1;  // unique identifier for the associated primitive (line, circle, ellipse, spline)

        // Primitives: Each half-edge is associated with a primitive (line, circle, ellipse, spline).
        // public PrimitiveDataStore EdgePrimitive = null;

        // For circle and ellipse type = 0, no start/end point, just the full primitive.
        // For type = 1, start/end points are defined by the primitive's parameterization.
        public int StartPtId { get; set; } = -1;  // Index of the start point in the vertex list

        public int EndPtId { get; set; } = -1;    // Index of the end point in the vertex list


        // --- Parameter range on the primitive, in the primitive's native parameter ---
        // Line:    t in [0, 1] along Line.Start->Line.End
        // Circle:  angle in [0, 2π), CCW, measured from +X in world frame
        // Ellipse: eccentric anomaly u in [0, 2π), CCW, measured in the ellipse's local frame
        // Spline:  knot parameter u in [knots[degree], knots[n+1]]

        // ---------------NOT USED -------------------
        //public double StartParam { get; set; } = 0.0;
        // public double EndParam { get; set; } = 0.0;



        // --- Orientation ---
        // false = evaluate the primitive's native parameterization from StartParam to EndParam
        // true  = the same geometric curve, but traversed in reverse (EndParam -> StartParam)
        // The ring traversal always follows the half-edge from StartPoint to EndPoint.
        public bool IsReversed { get; set; } = false;


        public int NextHalfEdgeId { get; set; } = -1;           // next half-edge CCW around the same region
        public int PrevHalfEdgeId { get; set; } = -1;           // previous half-edge (optional; derivable from Next)


        // --- Back-pointer to the region (one of the two adjacent regions) ---
        // Convention: this half-edge is on the boundary of the region to its LEFT
        // when traversed StartPoint -> EndPoint.
        public int LeftRegionId { get; set; } = -1;       // may be null for the outer infinite face


        public HalfEdgeStore(int halfEdgeId, int twinHalfEdgeId, int edgePrimitiveId, int startPtId, int endPtId, bool isReversed)
        {
            HalfEdgeId = halfEdgeId;
            TwinHalfEdgeId = twinHalfEdgeId;
            EdgePrimitiveId = edgePrimitiveId;
            StartPtId = startPtId;
            EndPtId = endPtId;
            //StartParam = startParam;
            //EndParam = endParam;
            IsReversed = isReversed;

            // Next, Prev, Twin, and LeftRegion are optional and can be set later
        }



    }
}
