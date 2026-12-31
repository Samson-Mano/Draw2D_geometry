using MathNet.Numerics.LinearAlgebra.Complex;
using OpenTK;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface_ver2.src.model_store.model_objects
{
    public class PlanarGraphStore
    {
        public Dictionary<int, NodeDataStore> NodeDatas { get; private set; } = new Dictionary<int, NodeDataStore>();

        public Dictionary<int, HalfEdgeStore> HalfEdgeDatas { get; private set; } = new Dictionary<int, HalfEdgeStore>();

        public Dictionary<int, RegionStore> RegionDatas { get; private set; } = new Dictionary<int, RegionStore>();

        public Dictionary<int, PrimitiveDataStore> PrimitiveDatas { get; private set; } = new Dictionary<int, PrimitiveDataStore>();

        public Vector2 GeomCenter { get; private set; } = new Vector2(0, 0);
        public Vector2 MinBounds { get; private set; } = new Vector2(-1, -1);
        public Vector2 MaxBounds { get; private set; } = new Vector2(1, 1);

        public double ModelScale { get; private set; } = 1.0;

        public PlanarGraphStore(Dictionary<int, NodeDataStore> t_nodedatas, Dictionary<int, HalfEdgeStore> t_halfedgedatas,
                    Dictionary<int, RegionStore> t_regiondatas,
                    Dictionary<int, PrimitiveDataStore> t_primitivedatas, Vector2 t_geomCenter, 
                    Vector2 t_minBounds, Vector2 t_maxBounds, double t_modelScale)
        {
            // Constructor to initialize the PlanarGraphStore with provided data
            // Used when loading from a saved BIN file 

            GeomCenter = t_geomCenter;
            MinBounds = t_minBounds;
            MaxBounds = t_maxBounds;
            ModelScale = t_modelScale;

            // Initialize the PlanarGraphStore with the provided data
            NodeDatas = new Dictionary<int, NodeDataStore>(t_nodedatas);
            HalfEdgeDatas = new Dictionary<int, HalfEdgeStore>(t_halfedgedatas);
            RegionDatas = new Dictionary<int, RegionStore>(t_regiondatas);
            PrimitiveDatas = new Dictionary<int, PrimitiveDataStore>(t_primitivedatas);

        }


        public PlanarGraphStore(List<PrimitiveDataStore> t_primitivedatas, Vector2 t_geomCenter, 
            Vector2 t_minBounds, Vector2 t_maxBounds, double t_modelScale)
        {
            // Main constructor to initialize the PlanarGraphStore with provided primitive data

            GeomCenter = t_geomCenter;
            MinBounds = t_minBounds;
            MaxBounds = t_maxBounds;
            ModelScale = t_modelScale;


            // Initialize the PlanarGraphStore with the provided primitive data
            PrimitiveDatas = new Dictionary<int, PrimitiveDataStore>(t_primitivedatas.Count);

            // (Re)Initialize the NodeDatas, HalfEdgeDatas, and RegionDatas dictionaries
            NodeDatas = new Dictionary<int, NodeDataStore>();
            HalfEdgeDatas = new Dictionary<int, HalfEdgeStore>();
            RegionDatas = new Dictionary<int, RegionStore>();


            foreach (PrimitiveDataStore primitive in t_primitivedatas)
            {
                PrimitiveDatas[primitive.PId] = primitive;


                // Create the NodeDatas
                if (primitive.PKind == PrimitiveKind.Line)
                {
                    // For Line, create two nodes for the start and end points
                    Vector2 StartPt = primitive.PointAt(0, false); // Start point of the line
                    Vector2 EndPt = primitive.PointAt(1, false);   // End point of the line

                    int startNodeId = CreateorGetNodeData(StartPt);
                    int endNodeId = CreateorGetNodeData(EndPt);

                    AddHalfEdge(primitive.PId, startNodeId, endNodeId, true);

                }
                else if (primitive.PKind == PrimitiveKind.Circle)
                {
                    if (primitive.CircleData.CurveType == ArcType.Full)
                    {
                        // For full circle, No Nodes are created, as it is a closed curve with no distinct start/end points.
                        AddHalfEdge(primitive.PId, -1, -1, false); // Use -1 for start and end node IDs for full circle

                    }
                    else if (primitive.CircleData.CurveType == ArcType.Arc)
                    {
                        // For Circle arc create nodes at the start and end points of the arc
                        Vector2 StartPt = primitive.PointAt(0, false); // Start point of the arc
                        Vector2 EndPt = primitive.PointAt(1, false);   // End point of the arc

                        int startNodeId = CreateorGetNodeData(StartPt);
                        int endNodeId = CreateorGetNodeData(EndPt);

                        AddHalfEdge(primitive.PId, startNodeId, endNodeId, true);

                    }

                }
                else if (primitive.PKind == PrimitiveKind.Ellipse)
                {
                    
                    if(primitive.EllipseData.CurveType == ArcType.Full)
                    {
                        // For full ellipse, No Nodes are created, as it is a closed curve with no distinct start/end points.
                        AddHalfEdge(primitive.PId, -1, -1, false); // Use -1 for start and end node IDs for full ellipse
                    }
                    else if (primitive.EllipseData.CurveType == ArcType.Arc)
                    {
                        // For Elliptical arc create nodes at the ends
                        Vector2 StartPt = primitive.PointAt(0, false); // Start point of the arc
                        Vector2 EndPt = primitive.PointAt(1, false);   // End point of the arc

                        int startNodeId = CreateorGetNodeData(StartPt);
                        int endNodeId = CreateorGetNodeData(EndPt);

                        AddHalfEdge(primitive.PId, startNodeId, endNodeId, true);

                    }
                }
                else if (primitive.PKind == PrimitiveKind.Spline)
                {
                    // For Spline, create nodes for each control point
                    Vector2 StartPt = primitive.PointAt(0, false); // Start point of the spline
                    Vector2 EndPt = primitive.PointAt(1, false);   // End point of the spline

                    int startNodeId = CreateorGetNodeData(StartPt);
                    int endNodeId = CreateorGetNodeData(EndPt);

                    AddHalfEdge(primitive.PId, startNodeId, endNodeId, true);

                }

            }


            // Set the NextHalfEdgeId and PrevHalfEdgeId for each half-edge based on the outgoing half-edges of the nodes
            foreach (HalfEdgeStore he in HalfEdgeDatas.Values)
            {
                he.SetNextPrevEdgeIds(HalfEdgeDatas, PrimitiveDatas);
            }


            // string debugstr = HalfEdgeDatas.Select(kvp => $"HalfEdgeId: {kvp.Key}, StartNodeId: {kvp.Value.StartPtId}, EndNodeId: {kvp.Value.EndPtId}").Aggregate((a, b) => a + "\n" + b);

            // string debugstr1 = HalfEdgeDatas.Select(kvp => $"HalfEdgeId: {kvp.Key}, Next ID: {kvp.Value.NextHalfEdgeId}, Prev ID: {kvp.Value.PrevHalfEdgeId}").Aggregate((a, b) => a + "\n" + b);

            // Create regions from half-edges for full circles and ellipses (type=0) that have no start/end points
            // and splines that are closed (start/end points coincide)
            AddClosedPrimitiveLoop();

            // Create regions from half-edges for closed loops of half-edges (start/end points coincide)
            AddClosedHalfEdgesLoop();

            // Nesting of regions
            PerformRegionNesting();


        }



        #region "Node Creation and Deduplication "
        // Bucket size = PT_TOL (in scaled space). Two points within PT_TOL are in the
        // same or adjacent buckets, so you only check ~9 buckets instead of all n nodes.
        private readonly Dictionary<(int, int), List<int>> _grid = new Dictionary<(int, int), List<int>>();
        private const float PT_TOL = 1e-3f;   // in scaled (100x100) space

        private (int bx, int by) Bucket(Vector2 scaledPt) =>
            ((int)Math.Floor(scaledPt.X / PT_TOL), (int)Math.Floor(scaledPt.Y / PT_TOL));

        private int CreateorGetNodeData(Vector2 newPt)
        {
            Vector2 scalednewPt = (newPt - GeomCenter) * (float)(100 / ModelScale);
            var (bx, by) = Bucket(scalednewPt);

            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (!_grid.TryGetValue((bx + dx, by + dy), out var bucket)) continue;
                    foreach (int id in bucket)
                    {
                        Vector2 scaledexistingPt = (NodeDatas[id].NodePoint - GeomCenter) * (float)(100 / ModelScale);

                        if (Vector2.Distance(scaledexistingPt, scalednewPt) < PT_TOL)
                            return id;
                    }
                }

            int newId = NodeDatas.Count;

            // Insert the new node into the NodeDatas dictionary and the spatial grid
            NodeDatas.Add(newId, new NodeDataStore(newId, newPt));

            // Insert the new node into the spatial grid
            if (!_grid.TryGetValue((bx, by), out var own))
                _grid[(bx, by)] = own = new List<int>();
            own.Add(newId);
            return newId;
        }
        #endregion




        private void AddHalfEdge(int edgePrimitiveId, int startNodeId, int endNodeId, bool attachNodes = true)
        {
            int heID = HalfEdgeDatas.Count;
            int twinHeID = heID + 1;

            HalfEdgeStore he = new HalfEdgeStore(heID, twinHeID, edgePrimitiveId, startNodeId, endNodeId, false);
            HalfEdgeStore twinHe = new HalfEdgeStore(twinHeID, heID, edgePrimitiveId, endNodeId, startNodeId, true);

            // Insert the half-edge and its twin into the HalfEdgeDatas dictionary
            HalfEdgeDatas.Add(heID, he);
            HalfEdgeDatas.Add(twinHeID, twinHe);


            if (attachNodes)
            {
                NodeDatas[startNodeId].OutgoingHalfEdgeIds.Add(heID);
                NodeDatas[endNodeId].OutgoingHalfEdgeIds.Add(twinHeID);
            }

        }



        private bool isIsolatedClosedPrimitive(HalfEdgeStore he)
        {
            // Get the primitive associated with the half-edge
            PrimitiveDataStore pData = PrimitiveDatas[he.EdgePrimitiveId];



            bool isFullCircle = pData.PKind == PrimitiveKind.Circle
                                && pData.CircleData != null && pData.CircleData.CurveType == ArcType.Full;

            bool isFullEllipse = pData.PKind == PrimitiveKind.Ellipse
                              && pData.EllipseData != null && pData.EllipseData.CurveType == ArcType.Full;

            // Spline: snapped to a single node (startPtId == endPtId, both valid) AND
            // geometrically closed within tolerance. The startPtId check is redundant if
            // startPtId == endPtId, but keep it for clarity.
            bool isClosedSpline = pData.PKind == PrimitiveKind.Spline
                               && he.StartPtId >= 0
                               && he.StartPtId == he.EndPtId;

            if (!(isFullCircle || isFullEllipse || isClosedSpline))
                return false;

            return true;
        }



        private void AddClosedPrimitiveLoop()
        {

            HashSet<int> visited = new HashSet<int>();

            foreach (HalfEdgeStore he in this.HalfEdgeDatas.Values)
            {
                // "Isolated closed primitive": no node attachment (sentinel startPtId < 0)
                // and it is a closed curve kind.
                bool isIsolatedClosed = isIsolatedClosedPrimitive(he);

                if (!isIsolatedClosed) continue;

                // Skip if we've already processed this loop via its twin
                if (visited.Contains(he.HalfEdgeId)) continue;

                // Enforce CCW orientation for the outer ring.
                // If the primitive traverses CW in world space, build a Reversed twin and use it.
                HalfEdgeStore ringHe = he;

                int heId = he.HalfEdgeId;
                if (SignedAreaOfClosedHalfEdge(he) < 0)
                {
                    heId = he.TwinHalfEdgeId;
                }


                // Mark both this half-edge and its twin as handled
                visited.Add(he.HalfEdgeId);
                visited.Add(he.TwinHalfEdgeId);

                // Create the RegionStore for the isolated closed primitive
                int regionId = RegionDatas.Count;
                List<int> outerRingHalfEdgeIds = new List<int> { heId };

                RegionStore rg = new RegionStore(regionId, outerRingHalfEdgeIds);

                // Insert the new region into the RegionDatas dictionary
                RegionDatas.Add(rg.RegionId, rg); // Add the region to the Regions dictionary

                // // Set the leftRegionId for the half-edge and its twin to point to the new region
                // HalfEdgeDatas[heId].LeftRegionId = regionId;
            }
        }



        // Numerically integrate 1/2 ∫ (x dy - y dx) around the closed half-edge.
        // Positive = CCW.
        private double SignedAreaOfClosedHalfEdge(HalfEdgeStore he, int n = 256)
        {
            double A = 0.0;
            // Sample-based shoelace for curves.
            // Per-half-edge (not cross-half-edge) to avoid accumulating gap error.

            Vector2 prev = this.PrimitiveDatas[he.EdgePrimitiveId].PointAt(0.0, he.IsReversed);
            for (int i = 1; i <= n; i++)
            {
                Vector2 cur = this.PrimitiveDatas[he.EdgePrimitiveId].PointAt((double)i / n, he.IsReversed);
                A += prev.X * cur.Y - cur.X * prev.Y;
                prev = cur;
            }

            return 0.5 * A;
        }



        private void AddClosedHalfEdgesLoop()
        {

            // Copy the half-edges to a working list, and mark them as unvisited.
            Dictionary<int, HalfEdgeStore> halfedge_dict = new Dictionary<int, HalfEdgeStore>(this.HalfEdgeDatas);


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


           /*
            // Step 2: Remove the open half-edges from the working list.
            bool isOpenHEFound = false;

            do
            {
                isOpenHEFound = false;
                remove_id.Clear();

                foreach (HalfEdgeStore he in halfedge_dict.Values)
                {
                    // Create a subset of half-edges other than the current half-edge to search.
                    Dictionary<int, HalfEdgeStore> otherHalfEdges = new Dictionary<int, HalfEdgeStore>(halfedge_dict);
                    otherHalfEdges.Remove(he.HalfEdgeId);
                    otherHalfEdges.Remove(he.TwinHalfEdgeId);

                    int s_id_count = 0, e_id_count = 0;

                    foreach (HalfEdgeStore other_he in otherHalfEdges.Values)
                    {
                        if (he.StartPtId == other_he.StartPtId || he.StartPtId == other_he.EndPtId)
                        {
                            s_id_count++;
                        }

                        if (he.EndPtId == other_he.EndPtId || he.EndPtId == other_he.StartPtId)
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
            */


            // Step 3: Build the regions from the closed loops of half-edges.
            HashSet<int> faceVisited = new HashSet<int>();

            foreach (HalfEdgeStore he in halfedge_dict.Values)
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
                List<int> loopHalfEdgesIds = new List<int>(ringIds.Count);
                foreach (int id in ringIds)
                {
                    loopHalfEdgesIds.Add(id);
                }


                // Create the RegionStore for the isolated closed primitive
                int regionId = RegionDatas.Count;

                RegionStore rg = new RegionStore(regionId, loopHalfEdgesIds);

                // Insert the new region into the RegionDatas dictionary
                RegionDatas.Add(rg.RegionId, rg); // Add the region to the Regions dictionary

            }


        }



        /// <summary>
        /// Signed area of a closed ring of half-edges, in world units squared.
        /// Positive for CCW (left-face) rings, negative for CW (right-face / infinite face) rings.
        /// Lines are computed exactly; curves are sampled at n segments per half-edge.
        /// </summary>
        private double SignedAreaOfRing(IReadOnlyDictionary<int, HalfEdgeStore> halfedge_dict,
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

                HalfEdgeStore he = halfedge_dict[id];

                PrimitiveDataStore pData = PrimitiveDatas[halfedge_dict[id].EdgePrimitiveId];

                if (pData.PKind == PrimitiveKind.Line)
                {
                    // Exact shoelace for a straight segment.
                    Vector2 a = pData.PointAt(0.0, he.IsReversed);
                    Vector2 b = pData.PointAt(1.0, he.IsReversed);
                    A += a.X * b.Y - b.X * a.Y;
                    continue;
                }

                // Sample-based shoelace for curves.
                // Per-half-edge (not cross-half-edge) to avoid accumulating gap error.
                Vector2 prev = pData.PointAt(0.0, he.IsReversed);

                //if (double.IsNaN(prev.X) || double.IsNaN(prev.Y))
                //    throw new InvalidOperationException($"NaN at PointAt(0) on half-edge {id}");

                for (int i = 1; i <= n; i++)
                {
                    Vector2 cur = pData.PointAt((double)i / n, he.IsReversed);

                    //if (double.IsNaN(cur.X) || double.IsNaN(cur.Y))
                    //    throw new InvalidOperationException($"NaN at PointAt({i}/{n}) on half-edge {id}");

                    A += prev.X * cur.Y - cur.X * prev.Y;
                    prev = cur;
                }
            }

            return 0.5 * A;
        }




        private void PerformRegionNesting()
        {
            // 1. Compute area and interior points for each region
            Dictionary<int, double> RegionSignedArea = new Dictionary<int, double>();
            Dictionary<int, Vector2> RegionInteriorPt = new Dictionary<int, Vector2>();


            foreach (RegionStore rg in RegionDatas.Values)
            {
                // Compute area and interior points for the face (for nesting tests)
                double area = SignedAreaOfRing(HalfEdgeDatas, rg.OuterRingHalfEdgeIds);
                Vector2 interiorPt = GetInteriorPoint(rg);

                RegionSignedArea.Add(rg.RegionId, area);
                RegionInteriorPt.Add(rg.RegionId, interiorPt);

            }

            // 2. Sort descending by area (largest first).
            List<int> sortedRegionIds = RegionSignedArea.OrderByDescending(kvp => Math.Abs(kvp.Value))
                                                            .Select(kvp => kvp.Key)
                                                            .ToList();

            // 3. Find the smallest containing parent for each regions.
            for (int i = 1; i < sortedRegionIds.Count; i++)
            {
                int childregionId = sortedRegionIds[i];
                Vector2 interiorPt = RegionInteriorPt[childregionId];

                for (int j = i - 1; j >= 0; j--) // Smallest of the larger faces first
                {
                    int parentregionId = sortedRegionIds[j];

                    if (IsPointInRing(interiorPt, RegionDatas[parentregionId].OuterRingHalfEdgeIds))
                    {
                        RegionDatas[childregionId].ParentRegionId = parentregionId;
                        RegionDatas[parentregionId].ChildRegionIds.Add(childregionId);
                        break;
                    }
                }

            }



            // 4. Assign holes: for each region at odd depth, its twin cycle is a hole of its parent.
            foreach (RegionStore r in RegionDatas.Values)
            {
                r.InnerRingHalfEdgeIds = new List<List<int>>();
            }



            foreach (RegionStore r in RegionDatas.Values)
            {
                // if (Depth(r) % 2 == 1 && r.Parent != null)

                if (r.ParentRegionId != -1)
                {
                    // r is a "hole" face — its twin boundary belongs to r.Parent's InnerRings.
                    List<int> OuterRingHalfEdgeIds = r.OuterRingHalfEdgeIds;

                    List<int> cwHole = OuterRingHalfEdgeIds
                        .Select(he => this.HalfEdgeDatas[he].TwinHalfEdgeId)
                        .Reverse()
                        .ToList();

                    RegionDatas[r.ParentRegionId].InnerRingHalfEdgeIds.Add(cwHole);

                }
            }

        }



        private Vector2 GetInteriorPoint(RegionStore rg)
        {
            // return a point on the boundary of the region, for nesting tests.

            const int SEGMENTS_PER_LINE = 1; // for sampling curves into points
            double lineparam_t_interval = 1.0 / (double)SEGMENTS_PER_LINE;

            const int SEGMENTS_PER_CURVE = 32; // for sampling curves into points 32
            double curveparam_t_interval = 1.0 / (double)SEGMENTS_PER_CURVE;

            double t = 0.0;

            var points = new List<Vector2>();

            foreach (int heId in rg.OuterRingHalfEdgeIds)
            {

                //if (!HalfEdgeDatas.TryGetValue(heId, out var he))
                //    throw new KeyNotFoundException($"Half-edge id {heId} not in HalfEdges dictionary");


                HalfEdgeStore he = HalfEdgeDatas[heId];
                PrimitiveDataStore pData = PrimitiveDatas[he.EdgePrimitiveId];


                if (pData.PKind == PrimitiveKind.Line)
                {
                    for (int i = 1; i <= SEGMENTS_PER_LINE; i++)
                    {
                        t = (double)i * lineparam_t_interval;
                        points.Add(pData.PointAt(t, he.IsReversed));
                    }
                }
                else if (pData.PKind == PrimitiveKind.Circle || pData.PKind == PrimitiveKind.Ellipse || pData.PKind == PrimitiveKind.Spline)
                {
                    for (int i = 1; i <= SEGMENTS_PER_CURVE; i++)
                    {
                        t = (double)i * curveparam_t_interval;
                        points.Add(pData.PointAt(t, he.IsReversed));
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

            foreach (int heId in ringIds)
            {
                // if (!HalfEdges.TryGetValue(heId, out var he))
                //    throw new KeyNotFoundException($"Half-edge id {heId} not in HalfEdges dictionary");

                HalfEdgeStore he = HalfEdgeDatas[heId];
                PrimitiveDataStore pData = PrimitiveDatas[he.EdgePrimitiveId];

                if (pData.PKind == PrimitiveKind.Line)
                {
                    Vector2 StartPoint = pData.PointAt(0.0, he.IsReversed);
                    Vector2 EndPoint = pData.PointAt(1.0, he.IsReversed);

                    Vector2 a = StartPoint, b =  EndPoint;
                    if ((a.Y > pt.Y) != (b.Y > pt.Y))
                    {
                        double x = a.X + (pt.Y - a.Y) * (b.X - a.X) / (b.Y - a.Y);
                        if (x > pt.X) crossings++;
                    }
                }
                else
                {
                    int n = 256;   // 64 for arcs, 128 for ellipses, 256 for splines
                    Vector2 prev = pData.PointAt(0.0, he.IsReversed);
                    for (int i = 1; i <= n; i++)
                    {
                        Vector2 cur = pData.PointAt((double)i / n, he.IsReversed);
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


        public double GetRegionArea(int regionId)
        {
            if (!RegionDatas.TryGetValue(regionId, out RegionStore region))
            {
                throw new ArgumentException($"Region with ID {regionId} does not exist.");
            }
            double area = SignedAreaOfRing(HalfEdgeDatas, region.OuterRingHalfEdgeIds);
            // Subtract the areas of inner rings (holes)
            foreach (var innerRing in region.InnerRingHalfEdgeIds)
            {
                area -= SignedAreaOfRing(HalfEdgeDatas, innerRing);
            }
            return area;
        }




    }
}
