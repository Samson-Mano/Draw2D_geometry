using dxf_to_surface.src.events_handler;
// OpenTK library
using OpenTK;
using OpenTK.Graphics;
using OpenTK.Graphics.OpenGL4;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Dynamic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;


namespace dxf_to_surface.src.model_store.drawing_objects
{
    public class planargraph_store
    {
        public const double PT_TOL = 1e-6;

        public class node_point_store
        {
            public int pointId;
            public Vector2 Point;
            public List<int> OutgoingHalfEdgesId = new List<int>();

            public node_point_store(int id, Vector2 p) { pointId = id; Point = p; }
        }



        public Dictionary<int, node_point_store> NodePoints { get; private set; } = new Dictionary<int, node_point_store>();


        private Dictionary<(long, long), List<int>> _buckets = new Dictionary<(long, long), List<int>>();
        private int _nextPointId = 0;

        public Dictionary<int, halfedge_store> HalfEdges { get; set; } = new Dictionary<int, halfedge_store>();

        public Dictionary<int, region_store> Regions { get; set; } = new Dictionary<int, region_store>();

        public List<earcutregion_store> EarcutRegions { get; set; } = new List<earcutregion_store>();

        public bool IsEarcutRegionsSet = false;

        private Vector2 geom_center;
        private float model_scale;



        public planargraph_store()
        {
            // Default constructor
        }


        public planargraph_store(linelist_store line_data,
            circlelist_store circle_data,
            ellipselist_store ellipse_data,
            splinelist_store spline_data,
            Vector2 geometry_center, double model_scale_factor)
        {

            this.geom_center = geometry_center;
            this.model_scale = (float)model_scale_factor;


            // ---- Lines ----
            foreach (var line in line_data.lineMap.Values)
            {
                AddHalfEdge(new halfedge_store
                {
                    Kind = PrimitiveKind.Line,
                    Line = line,
                    StartParam = 0.0,
                    EndParam = 1.0,
                    Reversed = false,
                    StartPoint = line.lineStartPt,
                    EndPoint = line.lineEndPt
                });
            }

            // ---- Circles ----
            foreach (var c in circle_data.circleMap.Values)
            {
                if (c.type == 0)   // full circle: isolated until split; skip node attach
                {
                    AddHalfEdge(new halfedge_store
                    {
                        Kind = PrimitiveKind.Circle,
                        Circle = c,
                        StartParam = 0.0,
                        EndParam = 2 * Math.PI,
                        Reversed = false,
                        StartPoint = c.GetCirclePoint(0.0),
                        EndPoint = c.GetCirclePoint(2 * Math.PI),
                        startPtId = -1,
                        endPtId = -1
                    }, attachNodes: false);
                }
                else               // arc
                {
                    AddHalfEdge(new halfedge_store
                    {
                        Kind = PrimitiveKind.Circle,
                        Circle = c,
                        StartParam = c.startAngle,
                        EndParam = c.endAngle,
                        Reversed = false,
                        StartPoint = c.arcStartPt,
                        EndPoint = c.arcEndPt
                    });
                }
            }

            // ---- Ellipses ----
            foreach (var e in ellipse_data.ellipseMap.Values)
            {
                if (e.type == 0)
                {
                    AddHalfEdge(new halfedge_store
                    {
                        Kind = PrimitiveKind.Ellipse,
                        Ellipse = e,
                        StartParam = 0.0,
                        EndParam = 2 * Math.PI,
                        Reversed = false,
                        StartPoint = e.GetEllipsePoint(0.0),
                        EndPoint = e.GetEllipsePoint(2 * Math.PI),
                        startPtId = -1,
                        endPtId = -1
                    }, attachNodes: false);
                }
                else
                {
                    AddHalfEdge(new halfedge_store
                    {
                        Kind = PrimitiveKind.Ellipse,
                        Ellipse = e,
                        StartParam = e.startParameter,
                        EndParam = e.endParameter,
                        Reversed = false,
                        StartPoint = e.arcStartPt,
                        EndPoint = e.arcEndPt
                    });
                }
            }

            // ---- Splines ----
            foreach (var s in spline_data.splineMap.Values)
            {
                AddHalfEdge(new halfedge_store
                {
                    Kind = PrimitiveKind.Spline,
                    Spline = s,
                    StartParam = s.knots[s.degree],
                    EndParam = s.knots[s.controlPoints.Count],
                    Reversed = false,
                    StartPoint = s.GetSplinePoint(s.knots[s.degree]),
                    EndPoint = s.GetSplinePoint(s.knots[s.controlPoints.Count])
                });
            }


            // Create regions from half-edges
            this.Regions = new Dictionary<int, region_store>();

            // Create regions from half-edges for full circles and ellipses (type=0) that have no start/end points
            // and splines that are closed (start/end points coincide)
            AddClosedPrimitiveLoop();


            // Create regions from half-edges for closed loops of half-edges (start/end points coincide)
            AddClosedHalfEdgesLoop();

            // Nesting of regions
            PerformRegionNesting();

            // Set the EarCut regions for triangulation and rendering
            IsEarcutRegionsSet = false;

            if (this.Regions.Count > 0)
            {
                SetEarcutRegions();
                IsEarcutRegionsSet = true;
            }

        }


        private void AddHalfEdge(halfedge_store he, bool attachNodes = true)
        {

            if (he.Kind == PrimitiveKind.Ellipse)
            {
                if (he.Ellipse != null)
                {
                    he.Ellipse.BuildArcLengthTable();
                }
            }

            if (he.Kind == PrimitiveKind.Spline)
            {
                if (he.Spline != null)
                {
                    he.Spline.BuildArcLengthTable();
                }
            }


            he.HalfEdgeId = this.HalfEdges.Count;
            he.TwinHalfEdgeId = this.HalfEdges.Count + 1; // will be set later when the twin is created

            halfedge_store twinhe = new halfedge_store
            {
                HalfEdgeId = he.TwinHalfEdgeId,
                TwinHalfEdgeId = he.HalfEdgeId,

                Kind = he.Kind,
                Line = he.Line,
                Circle = he.Circle,
                Ellipse = he.Ellipse,
                Spline = he.Spline,

                startPtId = -1,  // will be set later when the twin is created
                endPtId = -1,    // will be set later when the twin is created

                // Swap endpoints and parameters.
                StartParam = he.EndParam,
                EndParam = he.StartParam,
                Reversed = !he.Reversed,
                Length = he.Length,
                StartPoint = he.EndPoint,
                EndPoint = he.StartPoint
            };

            // Register the half-edge and its twin in the HalfEdges dictionary
            HalfEdges[he.HalfEdgeId] = he;
            HalfEdges[twinhe.HalfEdgeId] = twinhe;


            if (!attachNodes)
            {
                // Exit for full circles and ellipses (type=0) that have no start/end points
                return;
            }


            if (he.StartPoint == null || he.EndPoint == null) return; // safety

            var vStart = GetOrCreateNode(he.StartPoint);
            var vEnd = GetOrCreateNode(he.EndPoint);

            // Set the point ids for the half-edge and its twin
            he.startPtId = vStart.pointId;
            he.endPtId = vEnd.pointId;

            twinhe.startPtId = vEnd.pointId;
            twinhe.endPtId = vStart.pointId;


            // Each node records only its OUTGOING half-edges.
            vStart.OutgoingHalfEdgesId.Add(he.HalfEdgeId);  // outgoing from start
                                                            // Do NOT add to vEnd.HalfEdges here: those are "outgoing" lists.
                                                            // The twin (added later) will populate vEnd.HalfEdges when created.

            vEnd.OutgoingHalfEdgesId.Add(twinhe.HalfEdgeId);  // outgoing from end

        }



        private node_point_store GetOrCreateNode(Vector2 p)
        {
            const double PT_TOL = 1e-3;

            // Scale the point to the model's scale and center for bucketing
            double sx = (p.X - geom_center.X) * model_scale;
            double sy = (p.Y - geom_center.Y) * model_scale;


            long bx = (long)Math.Round(sx / PT_TOL);
            long by = (long)Math.Round(sy / PT_TOL);

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    var key = (bx + dx, by + dy);
                    if (!_buckets.TryGetValue(key, out var list)) continue;
                    foreach (var id in list)
                    {
                        var n = NodePoints[id];

                        double nx = (n.Point.X - geom_center.X) * model_scale;
                        double ny = (n.Point.Y - geom_center.Y) * model_scale;
                        double ddx = nx - sx, ddy = ny - sy;

                        if (ddx * ddx + ddy * ddy <= PT_TOL * PT_TOL) return n;
                    }
                }
            }


            node_point_store node = new node_point_store(_nextPointId++, p);
            NodePoints[node.pointId] = node;

            if (!_buckets.TryGetValue((bx, by), out var b))
            {
                _buckets[(bx, by)] = b = new List<int>();
            }

            b.Add(node.pointId);
            return node;

            //foreach (var node in NodePoints.Values)
            //    if ((node.Point - p).Length() <= PT_TOL) return node;
            //var node = new node_point_store(_nextNodeId++, p);
            //NodePoints[node.pointId] = node;
            //return node;
        }


        private bool isIsolatedClosedPrimitive(halfedge_store he)
        {
            bool isFullCircle = he.Kind == PrimitiveKind.Circle
                                && he.Circle != null && he.Circle.type == 0;

            bool isFullEllipse = he.Kind == PrimitiveKind.Ellipse
                              && he.Ellipse != null && he.Ellipse.type == 0;

            // Spline: snapped to a single node (startPtId == endPtId, both valid) AND
            // geometrically closed within tolerance. The startPtId check is redundant if
            // startPtId == endPtId, but keep it for clarity.
            bool isClosedSpline = he.Kind == PrimitiveKind.Spline
                               && he.startPtId >= 0
                               && he.startPtId == he.endPtId
                               && (he.StartPoint - he.EndPoint).Length <= PT_TOL;

            if (!(isFullCircle || isFullEllipse || isClosedSpline))
                return false;

            return true;
        }


        private void AddClosedPrimitiveLoop()
        {

            HashSet<int> visited = new HashSet<int>();

            foreach (halfedge_store he in this.HalfEdges.Values)
            {
                // "Isolated closed primitive": no node attachment (sentinel startPtId < 0)
                // and it is a closed curve kind.
                bool isIsolatedClosed = isIsolatedClosedPrimitive(he);

                if (!isIsolatedClosed) continue;

                // Skip if we've already processed this loop via its twin
                if (visited.Contains(he.HalfEdgeId)) continue;

                // Enforce CCW orientation for the outer ring.
                // If the primitive traverses CW in world space, build a Reversed twin and use it.
                halfedge_store ringHe = he;

                if (SignedAreaOfClosedHalfEdge(he) < 0)
                {
                    ringHe = MakeReversed(he);
                }


                // Mark both this half-edge and its twin as handled
                visited.Add(he.HalfEdgeId);
                if (he.TwinHalfEdgeId != -1) visited.Add(he.TwinHalfEdgeId);

                region_store region = new region_store
                {
                    RegionId = Regions.Count
                };

                region.AddIsolatedClosedPrimitive(ringHe);
                Regions[region.RegionId] = region; // Add the region to the Regions dictionary
            }
        }


        // Numerically integrate 1/2 ∫ (x dy - y dx) around the closed half-edge.
        // Positive = CCW.
        private static double SignedAreaOfClosedHalfEdge(halfedge_store he, int n = 256)
        {
            double A = 0.0;
            // Sample-based shoelace for curves.
            // Per-half-edge (not cross-half-edge) to avoid accumulating gap error.

            Vector2 prev = he.PointAt(0.0);
            for (int i = 1; i <= n; i++)
            {
                Vector2 cur = he.PointAt((double)i / n);
                A += prev.X * cur.Y - cur.X * prev.Y;
                prev = cur;
            }

            return 0.5 * A;
        }


        // Build a Reversed twin of a closed half-edge for outer-ring orientation fixes.
        private static halfedge_store MakeReversed(halfedge_store he)
        {
            return new halfedge_store
            {
                HalfEdgeId = he.HalfEdgeId,  // will be assigned when added to the graph
                Kind = he.Kind,
                Line = he.Line,
                Circle = he.Circle,
                Ellipse = he.Ellipse,
                Spline = he.Spline,
                startPtId = he.endPtId,
                endPtId = he.startPtId,
                StartParam = he.EndParam,
                EndParam = he.StartParam,
                Reversed = !he.Reversed,
                Length = he.Length,
                StartPoint = he.EndPoint,
                EndPoint = he.StartPoint,
                NextHalfEdgeId = -1,  // Not applicable for isolated closed primitives
                PrevHalfEdgeId = -1,  // Not applicable for isolated closed primitives
                TwinHalfEdgeId = -1  // Not applicable for isolated closed primitives
            };
        }


        private void AddClosedHalfEdgesLoop()
        {

            // Copy the half-edges to a working list, and mark them as unvisited.
            Dictionary<int, halfedge_store> halfedge_dict = new Dictionary<int, halfedge_store>(this.HalfEdges);


            // Step 1: Clear the half edges which are already part of a region (i.e., have a LeftRegion assigned).
            // Primitives that are part of a region (e.g., isolated closed primitives) will be skipped in the next step.
            List<int> remove_id = new List<int>();

            foreach (var he in halfedge_dict.Values)
            {
                bool isIsolatedClosed = isIsolatedClosedPrimitive(he);

                if (isIsolatedClosed)
                {
                    // Already part of a region, skip it.
                    remove_id.Add(he.HalfEdgeId);
                }
            }

            foreach (int r_id in remove_id)
            {
                halfedge_dict.Remove(r_id);
            }

            // Step 2: Remove the open half-edges from the working list.
            bool isOpenHEFound = false;

            do
            {
                isOpenHEFound = false;
                remove_id.Clear();

                foreach (halfedge_store he in halfedge_dict.Values)
                {
                    // Create a subset of half-edges other than the current half-edge to search.
                    Dictionary<int, halfedge_store> otherHalfEdges = new Dictionary<int, halfedge_store>(halfedge_dict);
                    otherHalfEdges.Remove(he.HalfEdgeId);
                    otherHalfEdges.Remove(he.TwinHalfEdgeId);

                    int s_id_count = 0, e_id_count = 0;

                    foreach (halfedge_store other_he in otherHalfEdges.Values)
                    {
                        if (he.startPtId == other_he.startPtId || he.startPtId == other_he.endPtId)
                        {
                            s_id_count++;
                        }

                        if (he.endPtId == other_he.endPtId || he.endPtId == other_he.startPtId)
                        {
                            e_id_count++;
                        }
                    }

                    if (s_id_count == 0 || e_id_count == 0)
                    {
                        isOpenHEFound = true;
                        remove_id.Add(he.HalfEdgeId);
                        // remove_id.Add(he.TwinHalfEdgeId);
                    }
                }


                foreach (int r_id in remove_id)
                {
                    halfedge_dict.Remove(r_id);
                }


            } while (isOpenHEFound == true);


            // Step 3: Build regions from the remaining closed half-edges.

            // Step 3A: Buld the Next and Prev links for each half-edge.
            // This is done by searching for the next half-edge that shares the same end point as the current half-edge's start point.
            foreach (halfedge_store he in halfedge_dict.Values)
            {
                he.setNextPrevLinks(halfedge_dict);
            }

            string halfedge_str = string.Join(", ", halfedge_dict.Values.Select(pt => $"{pt.PrevHalfEdgeId:F1} -> {pt.HalfEdgeId:F1} -> {pt.NextHalfEdgeId:F1} \n"));



            // Step 3B: Build the regions from the closed loops of half-edges.
            HashSet<int> faceVisited = new HashSet<int>();

            foreach (halfedge_store he in halfedge_dict.Values)
            {

                if (faceVisited.Contains(he.HalfEdgeId)) continue;

                // Walk the left face, collecting ids in order.
                List<int> ringIds = new List<int>();

                int cur = he.HalfEdgeId;
                bool closed = false;

                while (cur != -1)
                {
                    if (faceVisited.Add(cur) == false)
                    {
                        // If we return to the starting id, the face closed.
                        if (cur == he.HalfEdgeId)
                        {
                            closed = true;
                        }
                        break;
                    }

                    ringIds.Add(cur);
                    cur = halfedge_dict[cur].NextHalfEdgeId;
                }

                if (closed == false || ringIds.Count == 0)
                {
                    // The face did not close properly, or there are no half-edges in the face. Skip this face.
                    continue;
                }


                // Signed area: discard infinite face (negative or near-zero).
                double area = SignedAreaOfRing(halfedge_dict, ringIds);

                if (area <= 1e-12) continue;     // infinite face, or degenerate

                // Build the region (outer ring only for now).
                List<halfedge_store> loopHalfEdges = new List<halfedge_store>(ringIds.Count);
                foreach (int id in ringIds)
                {
                    loopHalfEdges.Add(halfedge_dict[id]);
                }

                region_store region = new region_store { RegionId = Regions.Count };
                region.AddOuterRing(loopHalfEdges);
                Regions[region.RegionId] = region; // Add the region to the Regions dictionary
            }


        }



        /// <summary>
        /// Signed area of a closed ring of half-edges, in world units squared.
        /// Positive for CCW (left-face) rings, negative for CW (right-face / infinite face) rings.
        /// Lines are computed exactly; curves are sampled at n segments per half-edge.
        /// </summary>
        private double SignedAreaOfRing(Dictionary<int, halfedge_store> halfedge_dict,
                                        List<int> ringIds,
                                        int n = 256)
        {
            if (ringIds == null || ringIds.Count == 0) return 0.0;
            if (n < 1) n = 1;

            double A = 0.0;

            foreach (int id in ringIds)
            {
                //if (!halfedge_dict.TryGetValue(id, out halfedge_store he))
                //    throw new KeyNotFoundException($"Half-edge id {id} not in halfedge_dict");

                halfedge_store he = halfedge_dict[id];


                if (he.Kind == PrimitiveKind.Line)
                {
                    // Exact shoelace for a straight segment.
                    Vector2 a = he.StartPoint;
                    Vector2 b = he.EndPoint;
                    A += a.X * b.Y - b.X * a.Y;
                    continue;
                }

                // Sample-based shoelace for curves.
                // Per-half-edge (not cross-half-edge) to avoid accumulating gap error.
                Vector2 prev = he.PointAt(0.0);

                //if (double.IsNaN(prev.X) || double.IsNaN(prev.Y))
                //    throw new InvalidOperationException($"NaN at PointAt(0) on half-edge {id}");

                for (int i = 1; i <= n; i++)
                {
                    Vector2 cur = he.PointAt((double)i / n);

                    //if (double.IsNaN(cur.X) || double.IsNaN(cur.Y))
                    //    throw new InvalidOperationException($"NaN at PointAt({i}/{n}) on half-edge {id}");

                    A += prev.X * cur.Y - cur.X * prev.Y;
                    prev = cur;
                }
            }

            return 0.5 * A;
        }



        private class face_store
        {
            public region_store Region;
            public double SignedArea;

            public Vector2 InteriorPt;  // a point inside the face, for nesting tests
        }


        private void PerformRegionNesting()
        {
            // 1. Compute area and interior points for each region
            List<face_store> faceList = new List<face_store>();

            foreach (region_store region in Regions.Values)
            {
                double area = SignedAreaOfRing(HalfEdges, region.OuterRingIds);
                face_store face = new face_store
                {
                    Region = region,
                    SignedArea = area
                };
                // Compute interior points for the face (for nesting tests)
                face.InteriorPt = GetInteriorPoint(region);
                faceList.Add(face);
            }

            // 2. Sort descending by area (largest first).
            faceList.Sort((a, b) => Math.Abs(b.SignedArea).CompareTo(Math.Abs(a.SignedArea)));

            // Reset all links before building them
            foreach (var face in faceList)
            {
                face.Region.ParentRegionId = -1;
                face.Region.ChildrenRegionIds = new List<int>();
            }


            // 3. Find the smallest containing parent for each face.
            for (int i = 1; i < faceList.Count; i++)
            {
                var child = faceList[i].Region;

                for (int j = i - 1; j >= 0; j--)   // smallest of the larger faces first
                {
                    if (IsPointInRing(faceList[i].InteriorPt, faceList[j].Region.OuterRingIds))
                    {
                        child.ParentRegionId = faceList[j].Region.RegionId;
                        faceList[j].Region.ChildrenRegionIds.Add(child.RegionId);
                        break;
                    }
                }
            }


            // 4. Assign holes: for each region at odd depth, its twin cycle is a hole of its parent.
            foreach (region_store r in Regions.Values)
            {
                r.InnerRingIds = new List<List<int>>();
            }



            foreach (region_store r in Regions.Values)
            {
                //if (r.RegionId == 3)
                //{
                //    int stop1 = 10;
                //    int Depth1 = Depth(r);
                //}


                // if (Depth(r) % 2 == 1 && r.Parent != null)

                if (r.ParentRegionId != -1)
                {
                    // r is a "hole" face — its twin boundary belongs to r.Parent's InnerRings.
                    List<int> OuterRingIds = r.OuterRingIds;

                    List<int> cwHole = OuterRingIds
                        .Select(he => this.HalfEdges[he].TwinHalfEdgeId)
                        .Reverse()
                        .ToList();

                    Regions[r.ParentRegionId].InnerRingIds.Add(cwHole);

                    // r.Parent.InnerRings.Add(cwHole);
                }
            }

        }


        private void SetEarcutRegions()
        {
            EarcutRegions.Clear();

            const int SEGMENTS_PER_LINE = 1; // for sampling curves into points
            double lineparam_t_interval = 1.0 / (double)SEGMENTS_PER_LINE;

            const int SEGMENTS_PER_CURVE = 100; // for sampling curves into points 256
            double curveparam_t_interval = 1.0 / (double)SEGMENTS_PER_CURVE;

            double t = 0.0;


            foreach (region_store r in Regions.Values)
            {
                // Convert the outer ring to a list of Vector2 points (CCW)
                List<Vector2> outerRing = new List<Vector2>();

                foreach (int heId in r.OuterRingIds)
                {
                    if (!HalfEdges.TryGetValue(heId, out var he))
                        throw new KeyNotFoundException($"Half-edge id {heId} not in HalfEdges dictionary");

                    if (he.Kind == PrimitiveKind.Line)
                    {
                        for (int i = 1; i <= SEGMENTS_PER_LINE; i++)
                        {
                            t = (double)i * lineparam_t_interval;
                            outerRing.Add(he.PointAt(t));
                        }
                    }
                    else if (he.Kind == PrimitiveKind.Circle || he.Kind == PrimitiveKind.Ellipse || he.Kind == PrimitiveKind.Spline)
                    {
                        for (int i = 1; i <= SEGMENTS_PER_CURVE; i++)
                        {
                            t = (double)i * curveparam_t_interval;
                            outerRing.Add(he.PointAt(t));
                        }
                    }

                }

                // string pts = string.Join(", ", outerRing.Select(pt => $"({pt.X:F3}, {pt.Y:F3})"));


                List<List<Vector2>> innerRings = new List<List<Vector2>>();

                foreach (List<int> innerRingIds in r.InnerRingIds)
                {
                    // Convert the inner ring to a list of Vector2 points (CW)
                    List<Vector2> innerRingPoints = new List<Vector2>();

                    foreach (int heId in innerRingIds)
                    {
                        if (!HalfEdges.TryGetValue(heId, out var he))
                            throw new KeyNotFoundException($"Half-edge id {heId} not in HalfEdges dictionary");


                        if (he.Kind == PrimitiveKind.Line)
                        {
                            for (int i = 1; i <= SEGMENTS_PER_LINE; i++)
                            {
                                t = (double)i * lineparam_t_interval;
                                innerRingPoints.Add(he.PointAt(t));
                            }
                        }
                        else if (he.Kind == PrimitiveKind.Circle || he.Kind == PrimitiveKind.Ellipse || he.Kind == PrimitiveKind.Spline)
                        {
                            for (int i = 1; i <= SEGMENTS_PER_CURVE; i++)
                            {
                                t = (double)i * curveparam_t_interval;
                                innerRingPoints.Add(he.PointAt(t));
                            }
                        }
                    }

                    innerRings.Add(innerRingPoints);
                }


                earcutregion_store er = new earcutregion_store();
                er.add_region(r.RegionId, outerRing, innerRings);


                EarcutRegions.Add(er);
            }
        }



        public void paint_regions()
        {
            if (IsEarcutRegionsSet == false)
            {
                return;
            }

            foreach (earcutregion_store er in EarcutRegions)
            {
                er.paint_region();
            }
        }

        public void paint_selected_regions_boundary()
        {
            if (IsEarcutRegionsSet == false)
            {
                return;
            }
            foreach (earcutregion_store er in EarcutRegions)
            {
                er.paint_selected_region_boundary();
            }
        }

        public void update_openTK_uniforms(drawing_events graphic_events_control)
        {
            if (IsEarcutRegionsSet == false)
            {
                return;
            }
            foreach (earcutregion_store er in EarcutRegions)
            {
                er.update_openTK_uniforms(graphic_events_control);
            }
        }


        //public int Depth(region_store r)
        //{
        //    int depth = 0;
        //    while (r.Parent != null)
        //    {
        //        depth++;
        //        r = r.Parent;
        //    }
        //    return depth;
        //}



        private Vector2 GetInteriorPoint(region_store region)
        {
            // return a point on the boundary of the region, for nesting tests.

            const int SEGMENTS_PER_LINE = 1; // for sampling curves into points
            double lineparam_t_interval = 1.0 / (double)SEGMENTS_PER_LINE;

            const int SEGMENTS_PER_CURVE = 32; // for sampling curves into points 32
            double curveparam_t_interval = 1.0 / (double)SEGMENTS_PER_CURVE;

            double t = 0.0;

            var points = new List<Vector2>();

            foreach (int heId in region.OuterRingIds)
            {
                if (!HalfEdges.TryGetValue(heId, out var he))
                    throw new KeyNotFoundException($"Half-edge id {heId} not in HalfEdges dictionary");

                if (he.Kind == PrimitiveKind.Line)
                {
                    for (int i = 1; i <= SEGMENTS_PER_LINE; i++)
                    {
                        t = (double)i * lineparam_t_interval;
                        points.Add(he.PointAt(t));
                    }
                }
                else if (he.Kind == PrimitiveKind.Circle || he.Kind == PrimitiveKind.Ellipse || he.Kind == PrimitiveKind.Spline)
                {
                    for (int i = 1; i <= SEGMENTS_PER_CURVE; i++)
                    {
                        t = (double)i * curveparam_t_interval;
                        points.Add(he.PointAt(t));
                    }
                }

            }



            // Put the scan line in the largest vertical gap, away from all vertices
            var ys = points.Select(v => v.Y).OrderBy(v => v).ToList();
            int k = 0;
            for (int i = 1; i + 1 < ys.Count; i++)
            {
                if (ys[i + 1] - ys[i] > ys[k + 1] - ys[k])
                {
                    k = i;
                }
            }

            float y = 0.5f * (ys[k] + ys[k + 1]);

            // Crossings against true edges.
            var xs = new List<float>();
            for (int i = 0, j = points.Count - 1; i < points.Count; j = i++)
            {
                Vector2 a = points[j], b = points[i];
                if ((a.Y > y) != (b.Y > y))
                {
                    xs.Add(a.X + (y - a.Y) * (b.X - a.X) / (b.Y - a.Y));
                }
            }
            xs.Sort();

            if (xs.Count < 2) return points[0];

            // Widest interior span.
            int best = 0;
            for (int i = 2; i + 1 < xs.Count; i += 2)
            {
                if (xs[i + 1] - xs[i] > xs[best + 1] - xs[best])
                {
                    best = i;
                }
            }

            return new Vector2(0.5f * (xs[best] + xs[best + 1]), y);
        }



        /// <summary>
        /// Returns true if `pt` is strictly inside the simple closed ring (outer ring only;
        /// ignores holes). Uses ray casting with a horizontal ray towards +X, sampled per
        /// half-edge with adaptive density.
        /// </summary>
        private bool IsPointInRing(Vector2 pt, List<int> ringIds)
        {
            int crossings = 0;

            foreach (var heId in ringIds)
            {
                if (!HalfEdges.TryGetValue(heId, out var he))
                    throw new KeyNotFoundException($"Half-edge id {heId} not in HalfEdges dictionary");

                if (he.Kind == PrimitiveKind.Line)
                {
                    Vector2 a = he.StartPoint, b = he.EndPoint;
                    if ((a.Y > pt.Y) != (b.Y > pt.Y))
                    {
                        double x = a.X + (pt.Y - a.Y) * (b.X - a.X) / (b.Y - a.Y);
                        if (x > pt.X) crossings++;
                    }
                }
                else
                {
                    int n = 256;   // 64 for arcs, 128 for ellipses, 256 for splines
                    Vector2 prev = he.PointAt(0.0);
                    for (int i = 1; i <= n; i++)
                    {
                        Vector2 cur = he.PointAt((double)i / n);
                        if ((prev.Y > pt.Y) != (cur.Y > pt.Y))
                        {
                            double x = prev.X + (pt.Y - prev.Y) * (cur.X - prev.X) / (cur.Y - prev.Y);
                            if (x > pt.X) crossings++;
                        }
                        prev = cur;
                    }
                }
            }

            return (crossings & 1) == 1;
        }

        ///// <summary>
        ///// Returns true if ALL points are inside the ring. (Debug helper; not used for nesting.)
        ///// </summary>
        //private bool IsAllPointsInRing(List<Vector2> points, List<halfedge_store> ring)
        //{
        //    foreach (var pt in points)
        //        if (!PointInRing(pt, ring))
        //            return false;
        //    return true;
        //}




        private double SignedAreaOfRing(List<halfedge_store> halfedge_list, int n = 256)
        {
            if (halfedge_list == null || halfedge_list.Count == 0) return 0.0;
            if (n < 1) n = 1;

            double A = 0.0;

            foreach (halfedge_store he in halfedge_list)
            {
                //if (!halfedge_dict.TryGetValue(id, out halfedge_store he))
                //    throw new KeyNotFoundException($"Half-edge id {id} not in halfedge_dict");

                if (he.Kind == PrimitiveKind.Line)
                {
                    // Exact shoelace for a straight segment.
                    Vector2 a = he.StartPoint;
                    Vector2 b = he.EndPoint;
                    A += a.X * b.Y - b.X * a.Y;
                    continue;
                }

                // Sample-based shoelace for curves.
                // Per-half-edge (not cross-half-edge) to avoid accumulating gap error.
                Vector2 prev = he.PointAt(0.0);

                //if (double.IsNaN(prev.X) || double.IsNaN(prev.Y))
                //    throw new InvalidOperationException($"NaN at PointAt(0) on half-edge {id}");

                for (int i = 1; i <= n; i++)
                {
                    Vector2 cur = he.PointAt((double)i / n);

                    //if (double.IsNaN(cur.X) || double.IsNaN(cur.Y))
                    //    throw new InvalidOperationException($"NaN at PointAt({i}/{n}) on half-edge {id}");

                    A += prev.X * cur.Y - cur.X * prev.Y;
                    prev = cur;
                }
            }

            return 0.5 * A;
        }



    }


}
