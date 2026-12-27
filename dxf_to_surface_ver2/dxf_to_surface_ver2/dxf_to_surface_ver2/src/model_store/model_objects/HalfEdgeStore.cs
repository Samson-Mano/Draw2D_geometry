using OpenTK;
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
        public int HalfEdgeId { get; private set; } = -1;
        public int TwinHalfEdgeId { get; private set; } = -1;           // the opposite-direction half-edge on the shared edge

        public int EdgePrimitiveId { get; private set; } = -1;  // unique identifier for the associated primitive (line, circle, ellipse, spline)

        // Primitives: Each half-edge is associated with a primitive (line, circle, ellipse, spline).
        // public PrimitiveDataStore EdgePrimitive = null;

        // For circle and ellipse type = 0, no start/end point, just the full primitive.
        // For type = 1, start/end points are defined by the primitive's parameterization.
        public int StartPtId { get; private set; } = -1;  // Index of the start point in the vertex list

        public int EndPtId { get; private set; } = -1;    // Index of the end point in the vertex list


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
        public bool IsReversed { get; private set; } = false;


        public int NextHalfEdgeId { get; private set; } = -1;           // next half-edge CCW around the same region
        public int PrevHalfEdgeId { get; private set; } = -1;           // previous half-edge (optional; derivable from Next)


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
            IsReversed = isReversed;

            // Next, Prev, Twin, and LeftRegion are optional and can be set later
            NextHalfEdgeId = -1;
            PrevHalfEdgeId = -1;

            LeftRegionId = -1;
        }


        public void SetNextPrevEdgeIds(IReadOnlyDictionary<int, HalfEdgeStore> halfEdgeDatas,
            IReadOnlyDictionary<int, PrimitiveDataStore> primitiveDatas)
        {

            if (StartPtId == -1 || EndPtId == -1 || StartPtId == EndPtId)
            {
                // Gaurd against isolated closed loops without start/end points (e.g., full circles, ellipses, or closed splines)
                return; // Cannot set Next/Prev for closed loops without start/end points 
            }

            // Set the Next and Prev links for this half-edge, using the provided dictionary of half-edges.
            SortedList<int, int> start_connected_edge_id = new SortedList<int, int>();
            SortedList<int, int> end_connected_edge_id = new SortedList<int, int>();

            double current_angle = 0.0;

            // Step 1: Find all half-edges connected to the start & end point of this half-edge

            foreach (HalfEdgeStore he in halfEdgeDatas.Values)
            {
                if (he.HalfEdgeId == this.HalfEdgeId || he.HalfEdgeId == this.TwinHalfEdgeId)
                {
                    // Skip self and twin   
                    continue;
                }

                if (he.EndPtId == this.StartPtId)
                {
                    // This half-edge start point is connected to the end point of another half-edge
                    Vector2 StartPoint = primitiveDatas[this.EdgePrimitiveId].PointAt(0.0, this.IsReversed);
                    Vector2 TangentAt = primitiveDatas[this.EdgePrimitiveId].TangentAt(0.001, this.IsReversed);

                    Vector2 heTangentAt = primitiveDatas[he.EdgePrimitiveId].TangentAt(0.999, he.IsReversed);


                    Vector2 ptA = StartPoint + TangentAt; // A point slightly along this half-edge
                    Vector2 ptB = StartPoint; // The start point of this half-edge
                    Vector2 ptC = StartPoint - heTangentAt; // A point slightly along the other half-edge

                    // Find the angle between the two vectors (ptB->ptA) and (ptB->ptC)
                    current_angle = get_angle_between(ptB, ptA, ptC);

                    int current_angle_int = (int)(current_angle * 10000); // Convert to int for sorting
                    start_connected_edge_id[current_angle_int] = he.HalfEdgeId;

                }

                // Find all half-edges connected to the end point of this half-edge
                if (he.StartPtId == this.EndPtId)
                {
                    // This half-edge end point is connected to the start point of another half-edge
                    Vector2 EndPoint = primitiveDatas[this.EdgePrimitiveId].PointAt(1.0, this.IsReversed);
                    Vector2 TangentAt = primitiveDatas[this.EdgePrimitiveId].TangentAt(0.999, this.IsReversed);

                    Vector2 heTangentAt = primitiveDatas[he.EdgePrimitiveId].TangentAt(0.001, he.IsReversed);

                    // Find the angle of the other half-edge's direction vector relative to the current half-edge's direction vector
                    Vector2 ptA = EndPoint - TangentAt; // A point slightly along this half-edge
                    Vector2 ptB = EndPoint; // The end point of this half-edge
                    Vector2 ptC = EndPoint + heTangentAt; // A point slightly along the other half-edge

                    // Find the angle between the two vectors (ptB->ptA) and (ptB->ptC)
                    current_angle = get_angle_between(ptB, ptA, ptC);

                    int current_angle_int = (int)(current_angle * 10000); // Convert to int for sorting
                    end_connected_edge_id[current_angle_int] = he.HalfEdgeId;

                }
            }


            // Step 3: Set the next and previous half-edges based on the sorted angles
            int start_w_edge_id = -1; // start_connected_edge_id.Values.First();
            int start_ccw_edge_id = -1; // start_connected_edge_id.Values.Last();

            if(start_connected_edge_id.Count != 0)
            {

                start_w_edge_id = start_connected_edge_id.Values.First();
                start_ccw_edge_id = start_connected_edge_id.Values.Last();
            }
            else
            {
                start_w_edge_id = this.TwinHalfEdgeId;
                start_ccw_edge_id = this.TwinHalfEdgeId;
            }

            int end_w_edge_id = -1; // end_connected_edge_id.Values.First();
            int end_ccw_edge_id = -1; // end_connected_edge_id.Values.Last();

            if (end_connected_edge_id.Count != 0)
            {
                end_w_edge_id = end_connected_edge_id.Values.First();
                end_ccw_edge_id = end_connected_edge_id.Values.Last();
            }
            else
            { 
                end_w_edge_id = this.TwinHalfEdgeId;
                end_ccw_edge_id = this.TwinHalfEdgeId;
            }


            // Set the next and previous half-edges Id for this half-edge

            //   prev \            / next
            //         \          /  
            //          S-------->E
            //         /   edge   \
            //        /            \ 



            this.PrevHalfEdgeId = start_w_edge_id;
            this.NextHalfEdgeId = end_ccw_edge_id;

        }


        public void SetNextPrevEdgeIds(int prevHalfEdgeId, int nextHalfEdgeId)
        {
            // Constructor for direct assignment of Next and Prev half-edge IDs without computing angles.

            this.PrevHalfEdgeId = prevHalfEdgeId;
            this.NextHalfEdgeId = nextHalfEdgeId;
        }


        private double get_angle_between(Vector2 origin_pt, Vector2 start_pt, Vector2 end_pt)
        {
            // Returns the CCW angle (degrees, in [0, 360)) from vector (origin -> start)
            // to vector (origin -> end). Robust near 0° and 180°.

            // Calculate the angle between two lines: (origin_pt -> start_pt) and (origin_pt -> end_pt)
            // Vector2 line1 = start_pt - orgin_pt;
            double dx1 = start_pt.X - origin_pt.X;
            double dy1 = start_pt.Y - origin_pt.Y;
            double dx2 = end_pt.X - origin_pt.X;
            double dy2 = end_pt.Y - origin_pt.Y;

            double cross = dx1 * dy2 - dy1 * dx2;
            double dot = dx1 * dx2 + dy1 * dy2;

            double angle_rad = Math.Atan2(cross, dot);   // [-π, π]
            if (angle_rad < 0) angle_rad += 2 * Math.PI; // [0, 2π)

            return angle_rad * (180.0 / Math.PI);
        }



    }
}
