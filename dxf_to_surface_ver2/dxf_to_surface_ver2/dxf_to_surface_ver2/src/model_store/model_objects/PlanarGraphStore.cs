using MathNet.Numerics.LinearAlgebra.Complex;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OpenTK;

namespace dxf_to_surface_ver2.src.model_store.model_objects
{
    public class PlanarGraphStore
    {
        public Dictionary<int, NodeDataStore> NodeDatas { get; private set; } = new Dictionary<int, NodeDataStore>();

        public Dictionary<int, HalfEdgeStore> HalfEdgeDatas { get; private set; } = new Dictionary<int, HalfEdgeStore>();

        public Dictionary<int, RegionStore> RegionDatas { get; private set; } = new Dictionary<int, RegionStore>();

        public Dictionary<int, PrimitiveDataStore> PrimitiveDatas { get; private set; } = new Dictionary<int, PrimitiveDataStore>();

        public Vector2 GeomCenter { get; private set; } = new Vector2(0, 0);
        public double ModelScale { get; private set; } = 1.0;


        public PlanarGraphStore(List<PrimitiveDataStore> t_primitivedatas, Vector2 t_geomCenter, double t_modelScale)
        {
            GeomCenter = t_geomCenter;
            ModelScale = t_modelScale;

            // Initialize the PlanarGraphStore with the provided primitive data
            PrimitiveDatas = new Dictionary<int, PrimitiveDataStore>(t_primitivedatas.Count);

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
                    if (primitive.CircleData.Type == ArcType.Full)
                    {
                        // For full circle, No Nodes are created, as it is a closed curve with no distinct start/end points.
                        AddHalfEdge(primitive.PId, -1, -1, false); // Use -1 for start and end node IDs for full circle

                    }
                    else if (primitive.CircleData.Type == ArcType.Arc)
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
                    
                    if(primitive.EllipseData.Type == ArcType.Full)
                    {
                        // For full ellipse, No Nodes are created, as it is a closed curve with no distinct start/end points.
                        AddHalfEdge(primitive.PId, -1, -1, false); // Use -1 for start and end node IDs for full ellipse
                    }
                    else if (primitive.EllipseData.Type == ArcType.Arc)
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
            Vector2 scalednewPt = (newPt - GeomCenter) * (float)ModelScale;
            var (bx, by) = Bucket(scalednewPt);

            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (!_grid.TryGetValue((bx + dx, by + dy), out var bucket)) continue;
                    foreach (int id in bucket)
                    {
                        Vector2 scaledexistingPt = (NodeDatas[id].NodePoint - GeomCenter) * (float)ModelScale;

                        if (Vector2.Distance(scaledexistingPt, scalednewPt) < PT_TOL)
                            return id;
                    }
                }

            int newId = NodeDatas.Count;
            NodeDatas[newId] = new NodeDataStore(newId, newPt);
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


            HalfEdgeDatas.Add(heID, he);
            HalfEdgeDatas.Add(twinHeID, twinHe);


            if (attachNodes)
            {
                NodeDatas[startNodeId].OutgoingHalfEdgeIds.Add(heID);
                NodeDatas[endNodeId].OutgoingHalfEdgeIds.Add(twinHeID);
            }

        }


        public PlanarGraphStore(Dictionary<int, NodeDataStore> t_nodedatas,
            Dictionary<int, HalfEdgeStore> t_halfedgedatas,
            Dictionary<int, RegionStore> t_regiondatas,
            Dictionary<int, PrimitiveDataStore> t_primitivedatas, Vector2 t_geomCenter, double t_modelScale)
        {
            // Constructor to initialize the PlanarGraphStore with provided data
            // Used when loading from a saved BIN file 

            GeomCenter = t_geomCenter;
            ModelScale = t_modelScale;

            // Initialize the PlanarGraphStore with the provided data
            NodeDatas = new Dictionary<int, NodeDataStore>(t_nodedatas);
            HalfEdgeDatas = new Dictionary<int, HalfEdgeStore>(t_halfedgedatas);
            RegionDatas = new Dictionary<int, RegionStore>(t_regiondatas);
            PrimitiveDatas = new Dictionary<int, PrimitiveDataStore>(t_primitivedatas);

        }



    }
}
