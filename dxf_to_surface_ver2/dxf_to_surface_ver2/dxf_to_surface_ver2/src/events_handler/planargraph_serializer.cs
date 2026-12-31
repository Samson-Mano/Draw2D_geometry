using dxf_to_surface_ver2.src.model_store.drawing_objects;
using OpenTK;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using dxf_to_surface_ver2.src.model_store.model_objects;
using dxf_to_surface_ver2.src.model_store.model_objects.Geometry_Primitives;

namespace dxf_to_surface_ver2.src.events_handler
{
    public static class planargraph_serializer
    {

        // Vector2 <-> two floats
        public static void WriteVector2(this BinaryWriter w, OpenTK.Vector2 v)
        {
            w.Write(v.X);
            w.Write(v.Y);
        }

        public static OpenTK.Vector2 ReadVector2(this BinaryReader r)
        {
            float x = r.ReadSingle();
            float y = r.ReadSingle();
            return new OpenTK.Vector2(x, y);
        }

        public static void WriteVector2List(this BinaryWriter w, List<OpenTK.Vector2> list)
        {
            w.Write(list?.Count ?? 0);
            if (list != null)
                foreach (var v in list) w.WriteVector2(v);
        }

        public static List<OpenTK.Vector2> ReadVector2List(this BinaryReader r)
        {
            int count = r.ReadInt32();
            var list = new List<OpenTK.Vector2>(count);
            for (int i = 0; i < count; i++) list.Add(r.ReadVector2());
            return list;
        }


        // List<int> with length prefix
        public static void WriteIntList(this BinaryWriter w, List<int> list)
        {
            w.Write(list?.Count ?? 0);
            if (list != null)
                foreach (var v in list) w.Write(v);
        }

        public static List<int> ReadIntList(this BinaryReader r)
        {
            int count = r.ReadInt32();
            var list = new List<int>(count);
            for (int i = 0; i < count; i++) list.Add(r.ReadInt32());
            return list;
        }


        public static void WriteDoubleList(this BinaryWriter w, List<double> list)
        {
            w.Write(list?.Count ?? 0);
            if (list != null)
                foreach (var v in list) w.Write(v);
        }

        public static List<double> ReadDoubleList(this BinaryReader r)
        {
            int count = r.ReadInt32();
            var list = new List<double>(count);
            for (int i = 0; i < count; i++) list.Add(r.ReadDouble());
            return list;
        }


        //__________________________________________________________________________________________________________________
        //__________________________________________________________________________________________________________________
        // Bump this whenever the format changes incompatibly.
        private const int FORMAT_VERSION = 1;
        private const uint MAGIC = 0x504C4E52; // "PLNR"

        public static void export_FDM_surface(string filePath, PlanarGraphStore planargraph)
        {
            if (planargraph == null)
            {
                MessageBox.Show("Planargraph is null", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }


            if (string.IsNullOrEmpty(filePath))
            {
                MessageBox.Show("FilePath is empty", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Write to a temp file first, then move — avoids a corrupt file if
            // the process crashes mid-write.
            string tmpPath = filePath + ".tmp";

            using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                using (var bw = new BinaryWriter(fs))
                {
                    // ---- Header ----
                    bw.Write(MAGIC);
                    bw.Write(FORMAT_VERSION);

                    // ---- NodePoints ----
                    // Dictionary<int, node_point_store>
                    bw.Write(planargraph.NodeDatas.Count);
                    foreach (KeyValuePair<int, NodeDataStore> kvp in planargraph.NodeDatas)
                    {
                        NodeDataStore np = kvp.Value;

                        bw.Write(kvp.Key);          // dictionary key
                        bw.Write(np.NodeId);
                        bw.WriteVector2(np.NodePoint);         // Vector2 -> 2 floats
                        bw.WriteIntList(np.OutgoingHalfEdgeIds);
                    }

                    // ---- HalfEdges ----
                    bw.Write(planargraph.HalfEdgeDatas.Count);
                    foreach (KeyValuePair<int, HalfEdgeStore> kvp in planargraph.HalfEdgeDatas)
                    {
                        bw.Write(kvp.Key);
                        WriteHalfEdge(bw, kvp.Value);
                    }

                    // ---- Regions ----
                    bw.Write(planargraph.RegionDatas.Count);
                    foreach (KeyValuePair<int, RegionStore> kvp in planargraph.RegionDatas)
                    {
                        bw.Write(kvp.Key);
                        WriteRegion(bw, kvp.Value);
                    }


                    // ---- Primitives ----
                    bw.Write(planargraph.PrimitiveDatas.Count);
                    foreach (var kvp in planargraph.PrimitiveDatas)
                    {
                        bw.Write(kvp.Key);
                        WritePrimitives(bw, kvp.Value);
                    }

                    // Write the Geometry Center and Model Scale
                    bw.WriteVector2(planargraph.GeomCenter);
                    bw.WriteVector2(planargraph.MinBounds);
                    bw.WriteVector2(planargraph.MaxBounds);
                    bw.Write(planargraph.ModelScale);


                    // ---- Trailing marker (sanity check on read) ----
                    bw.Write(MAGIC);
                }

                // Atomic-ish replace
                if (File.Exists(filePath)) File.Delete(filePath);
                File.Move(tmpPath, filePath);
            }
        }

        // ---- Per-type writers for the Primitives ----
        private static void WritePrimitives(BinaryWriter bw, PrimitiveDataStore pdata)
        {
            bw.Write((byte)pdata.PKind);   // 0=Line, 1=Circle, 2=Ellipse, 3=Spline

            switch (pdata.PKind)
            {
                case PrimitiveKind.Line: WriteLine(bw, pdata); break;
                case PrimitiveKind.Circle: WriteCircle(bw, pdata); break;
                case PrimitiveKind.Ellipse: WriteEllipse(bw, pdata); break;
                case PrimitiveKind.Spline: WriteSpline(bw, pdata); break;
            }

        }

        private static void WriteLine(BinaryWriter bw, PrimitiveDataStore pdata)
        {
            // Line-specific data: line_id, startPt, endPt
            bw.Write(pdata.LineData.LineId); // Int
            bw.WriteVector2(pdata.LineData.LineStartPt);
            bw.WriteVector2(pdata.LineData.LineEndPt);

        }

        private static void WriteCircle(BinaryWriter bw, PrimitiveDataStore pdata)
        {
            // Circle-specific data: circle_id, centerPt, radius
            bw.Write(pdata.CircleData.CircleId); // Int
            bw.WriteVector2(pdata.CircleData.CircleCenterPt);
            bw.Write(pdata.CircleData.CircleRadius); // double
            bw.Write(pdata.CircleData.StartAngle); // double
            bw.Write(pdata.CircleData.EndAngle); // double

            int type = pdata.CircleData.CurveType == ArcType.Full ? 0 : 1; // 0 for full circle, 1 for arc

            bw.Write(type); // Int 0 for full circle, 1 for arc

        }

        private static void WriteEllipse(BinaryWriter bw, PrimitiveDataStore pdata)
        {
            // Ellipse-specific data: ellipse_id, centerPt, majorAxisPt, minorAxisLength
            bw.Write(pdata.EllipseData.EllipseId); // Int
            bw.WriteVector2(pdata.EllipseData.EllipseCenterPt);
            bw.Write(pdata.EllipseData.EllipseMajorRadius); // double
            bw.Write(pdata.EllipseData.EllipseMinorRadius); // double
            bw.Write(pdata.EllipseData.EllipseRotationAngle); // double
            bw.Write(pdata.EllipseData.StartAngle); // double
            bw.Write(pdata.EllipseData.EndAngle); // double

            int type = pdata.EllipseData.CurveType == ArcType.Full ? 0 : 1; // 0 for full ellipse, 1 for elliptical arc

            bw.Write(type);

        }

        private static void WriteSpline(BinaryWriter bw, PrimitiveDataStore pdata)
        {
            // Spline-specific data: spline_id, controlPoints, degree
            bw.Write(pdata.SplineData.SplineId); // Int
            bw.Write(pdata.SplineData.Degree); // Int
            bw.WriteVector2List(pdata.SplineData.ControlPoints); // List<Vector2>
            bw.WriteDoubleList(pdata.SplineData.Weights); // List<double>
            bw.WriteDoubleList(pdata.SplineData.Knots); // List<double>
            bw.Write(pdata.SplineData.IsClosed); // bool
            bw.Write(pdata.SplineData.IsPeriodic); // bool
            bw.Write(pdata.SplineData.IsRational); // bool
            bw.WriteVector2List(pdata.SplineData.FitPoints); // List<Vector2>

        }

        private static void WriteHalfEdge(BinaryWriter bw, HalfEdgeStore he)
        {
            bw.Write(he.HalfEdgeId); // Identifier for the half-edge
            bw.Write(he.TwinHalfEdgeId); // Opposite-direction half-edge on the shared edge

            bw.Write(he.EdgePrimitiveId); // Identifier for the associated primitive

            bw.Write(he.StartPtId); // Index of the start point in the vertex list
            bw.Write(he.EndPtId); // Index of the end point in the vertex list

            // bw.Write(he.StartParam); // Start parameter of the half-edge
            // bw.Write(he.EndParam); // End parameter of the half-edge

            bw.Write(he.IsReversed); // Indicates if the half-edge is reversed

            bw.Write(he.NextHalfEdgeId); // Next half-edge CCW around the same region
            bw.Write(he.PrevHalfEdgeId); // Previous half-edge 
  
            bw.Write(he.LeftRegionId); // Identifier for the left region

        }

        private static void WriteRegion(BinaryWriter bw, RegionStore rg)
        {

            bw.Write(rg.RegionId); // Unique identifier for the region

            bw.WriteIntList(rg.OuterRingHalfEdgeIds); // List of outer ring IDs


            // Write the inner ring count
            bw.Write(rg.InnerRingHalfEdgeIds.Count);

            foreach (List<int> innerRing in rg.InnerRingHalfEdgeIds)
            {
                bw.WriteIntList(innerRing);
            }

            // Write the parent region ID if it exists, otherwise write -1
            bw.Write(rg.ParentRegionId);

            // Write the children region IDs
            bw.WriteIntList(rg.ChildRegionIds); // List of child region IDs
            
        }




        //__________________________________________________________________________________________________________________
        //__________________________________________________________________________________________________________________
        public static PlanarGraphStore import_FDM_surface(string filePath)
        {
            if (!File.Exists(filePath))
            {
                MessageBox.Show($"File not found: {filePath}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }

            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                using (var br = new BinaryReader(fs))
                {
                    // ---- Header ----
                    uint magic = br.ReadUInt32();
                    if (magic != 0x504C4E52) // "PLNR"
                    {
                        MessageBox.Show($"Not a planargraph file (bad magic): {magic:X8}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return null;
                    }

                    int version = br.ReadInt32();
                    if (version != 1)
                    {
                        MessageBox.Show($"Unsupported format version: {version}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return null;
                    }

          
                    // ---- NodePoints ----
                    int nodeCount = br.ReadInt32();

                    Dictionary<int, NodeDataStore> nodePoints = new Dictionary<int, NodeDataStore>(nodeCount);

                    for (int i = 0; i < nodeCount; i++)
                    {
                        int key = br.ReadInt32();
                        int pointId = br.ReadInt32();
                        OpenTK.Vector2 pt = br.ReadVector2();
                        List<int> outgoingIds = br.ReadIntList();

                       NodeDataStore nd = new NodeDataStore(pointId, pt);
                        nd.OutgoingHalfEdgeIds = outgoingIds;
                        nodePoints[key] = nd;
                    }

                    // ---- HalfEdges ----
                    int heCount = br.ReadInt32();
                    Dictionary<int, HalfEdgeStore> halfEdges = new Dictionary<int, HalfEdgeStore>(heCount);

                    for (int i = 0; i < heCount; i++)
                    {
                        int key = br.ReadInt32();
                        halfEdges[key] = ReadHalfEdge(br);
                    }


                    // ---- Regions ----
                    int regionCount = br.ReadInt32();
                    Dictionary<int, RegionStore> regions = new Dictionary<int, RegionStore>(regionCount);

                    for (int i = 0; i < regionCount; i++)
                    {
                        int key = br.ReadInt32();
                        regions[key] = ReadRegion(br);

                    }


                    // ---- Primitives ----
                    int primitiveCount = br.ReadInt32();
                    Dictionary<int, PrimitiveDataStore> primitives = new Dictionary<int, PrimitiveDataStore>(primitiveCount);

                    for (int i = 0; i < primitiveCount; i++)
                    {
                        int key = br.ReadInt32();
                        primitives[key] = ReadPrimitives(br);
                    }

                    // Read the Geometry Center and Model Scale
                    OpenTK.Vector2 GeomCenter = br.ReadVector2();
                    OpenTK.Vector2 MinBounds = br.ReadVector2();
                    OpenTK.Vector2 MaxBounds = br.ReadVector2();
                    double GeomScale = br.ReadDouble();

                    // Create the PlanarGraphStore with the read data
                    PlanarGraphStore pg = new PlanarGraphStore(
                        nodePoints,
                        halfEdges,
                        regions,
                        primitives,
                        GeomCenter,
                        MinBounds,
                        MaxBounds,
                        GeomScale
                    );



                    // ---- Trailing marker ----
                    uint endMagic = br.ReadUInt32();
                    if (endMagic != 0x504C4E52)
                    {
                        MessageBox.Show($"File truncated or corrupted (bad end marker): {endMagic:X8}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return null;
                    }
                    
                    return pg;
                }
            }
        }

        // ---- Per-type readers for the Primitives ----

        private static PrimitiveDataStore ReadPrimitives(BinaryReader br)
        {
            PrimitiveDataStore pdata = null;
            PrimitiveKind PKind= (PrimitiveKind)br.ReadByte();

            switch (PKind)
            {
                case PrimitiveKind.Line: ReadLine(br,ref pdata); break;
                case PrimitiveKind.Circle: ReadCircle(br, ref pdata); break;
                case PrimitiveKind.Ellipse: ReadEllipse(br,ref pdata); break;
                case PrimitiveKind.Spline: ReadSpline(br, ref pdata); break;
                default:
                    {
                        MessageBox.Show($"Unknown PrimitiveKind in file: {PKind}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        break;
                    }
            }

            return pdata;
        }

        private static void ReadLine(BinaryReader br, ref PrimitiveDataStore pdata)
        {
            int LineId = br.ReadInt32();
            OpenTK.Vector2 LineStartPt = br.ReadVector2();
            OpenTK.Vector2 LineEndPt = br.ReadVector2();

            pdata = new PrimitiveDataStore(LineId, LineStartPt, LineEndPt);
        }

        private static void ReadCircle(BinaryReader br, ref PrimitiveDataStore pdata)
        {
            int CircleId = br.ReadInt32();
            OpenTK.Vector2 CircleCenterPt = br.ReadVector2();
            double CircleRadius = br.ReadDouble();
            double StartAngle = br.ReadDouble();
            double EndAngle = br.ReadDouble();
            int type = br.ReadInt32();

            ArcType arcType = (type == 0) ? ArcType.Full : ArcType.Arc;

            pdata = new PrimitiveDataStore(CircleId, CircleCenterPt, CircleRadius, StartAngle, EndAngle, arcType);

        }

        private static void ReadEllipse(BinaryReader br, ref PrimitiveDataStore pdata)
        {
            int EllipseId = br.ReadInt32();
            OpenTK.Vector2 EllipseCenterPt = br.ReadVector2();
            double EllipseMajorRadius = br.ReadDouble();
            double EllipseMinorRadius = br.ReadDouble();
            double EllipseRotationAngle = br.ReadDouble();
            double StartAngle = br.ReadDouble();
            double EndAngle = br.ReadDouble();

            int type = br.ReadInt32();

            ArcType arcType = (type == 0) ? ArcType.Full : ArcType.Arc;

            pdata = new PrimitiveDataStore(EllipseId, EllipseCenterPt, EllipseMajorRadius, EllipseMinorRadius,
                EllipseRotationAngle, StartAngle, EndAngle, arcType);
        }

        private static void ReadSpline(BinaryReader br, ref PrimitiveDataStore pdata)
        {
            int SplineId = br.ReadInt32();
            int Degree = br.ReadInt32();
            List<OpenTK.Vector2> ControlPoints = br.ReadVector2List();
            List<double> Weights = br.ReadDoubleList();
            List<double> Knots = br.ReadDoubleList();
            bool IsClosed = br.ReadBoolean();
            bool IsPeriodic = br.ReadBoolean();
            bool IsRational = br.ReadBoolean();
            List<OpenTK.Vector2> FitPoints = br.ReadVector2List();

            pdata = new PrimitiveDataStore(SplineId, Degree, ControlPoints, Weights, Knots,
                IsClosed, IsPeriodic, IsRational, FitPoints);

        }

        // ---- Per-type readers ----

        private static HalfEdgeStore ReadHalfEdge(BinaryReader br)
        {
            int HalfEdgeId = br.ReadInt32();
            int TwinHalfEdgeId = br.ReadInt32();

            int PrimitiveId = br.ReadInt32();

            int StartPtId = br.ReadInt32();
            int EndPtId = br.ReadInt32();

            // double StartParam = br.ReadDouble();
            // double EndParam = br.ReadDouble();

            bool IsReversed = br.ReadBoolean();

            int NextHalfEdgeId = br.ReadInt32();
            int PrevHalfEdgeId = br.ReadInt32();
    

            int LeftRegionId = br.ReadInt32();

            HalfEdgeStore he = new HalfEdgeStore(HalfEdgeId, TwinHalfEdgeId, PrimitiveId, 
                StartPtId, EndPtId, IsReversed);

            he.SetNextPrevEdgeIds(prevHalfEdgeId: PrevHalfEdgeId, nextHalfEdgeId: NextHalfEdgeId);
                        
            he.LeftRegionId = LeftRegionId;

            return he;
        }

        private static RegionStore ReadRegion(BinaryReader br)
        {
            int regionId = br.ReadInt32();

            List<int> outerRingIds = br.ReadIntList();

            int InnerRingCount = br.ReadInt32();

            List<List<int>> innerRingIds = new List<List<int>>(InnerRingCount);

            for (int i = 0; i < InnerRingCount; i++)
            {
                List<int> innerRing = br.ReadIntList();
                innerRingIds.Add(innerRing);
            }

            int ParentRegionId = br.ReadInt32();

            List<int> ChildrenRegionIds = br.ReadIntList();

            // Region is stored as direct assignment
            RegionStore rg = new RegionStore(regionId, outerRingIds);

            rg.InnerRingHalfEdgeIds = innerRingIds;
            rg.ParentRegionId = ParentRegionId;
            rg.ChildRegionIds = ChildrenRegionIds;


            return rg;
        }

      


    }
}
