using dxf_to_surface.src.model_store.drawing_objects;
using OpenTK;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;


namespace dxf_to_surface.src.events_handler
{
    public static class planargraph_serializer
    {

        // Vector2 <-> two floats
        public static void WriteVector2(this BinaryWriter w, Vector2 v)
        {
            w.Write(v.X);
            w.Write(v.Y);
        }

        public static Vector2 ReadVector2(this BinaryReader r)
        {
            float x = r.ReadSingle();
            float y = r.ReadSingle();
            return new Vector2(x, y);
        }

        public static void WriteVector2List(this BinaryWriter w, List<Vector2> list)
        {
            w.Write(list?.Count ?? 0);
            if (list != null)
                foreach (var v in list) w.WriteVector2(v);
        }

        public static List<Vector2> ReadVector2List(this BinaryReader r)
        {
            int count = r.ReadInt32();
            var list = new List<Vector2>(count);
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

        public static void export_FDM_surface(string filePath, planargraph_store planargraph)
        {
            if (planargraph == null) throw new ArgumentNullException(nameof(planargraph));
            if (string.IsNullOrEmpty(filePath)) throw new ArgumentException("filePath is empty", nameof(filePath));

            // Write to a temp file first, then move — avoids a corrupt file if
            // the process crashes mid-write.
            string tmpPath = filePath + ".tmp";

            using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var bw = new BinaryWriter(fs))
            {
                // ---- Header ----
                bw.Write(MAGIC);
                bw.Write(FORMAT_VERSION);

                // ---- NodePoints ----
                // Dictionary<int, node_point_store>
                bw.Write(planargraph.NodePoints.Count);
                foreach (var kvp in planargraph.NodePoints)
                {
                    var np = kvp.Value;
                    bw.Write(kvp.Key);          // dictionary key
                    bw.Write(np.pointId);
                    bw.WriteVector2(np.Point);         // Vector2 -> 2 floats
                    bw.WriteIntList(np.OutgoingHalfEdgesId);
                }

                // ---- HalfEdges ----
                bw.Write(planargraph.HalfEdges.Count);
                foreach (var kvp in planargraph.HalfEdges)
                {
                    bw.Write(kvp.Key);
                    WriteHalfEdge(bw, kvp.Value);
                }

                // ---- Regions ----
                bw.Write(planargraph.Regions.Count);
                foreach (var region in planargraph.Regions)
                    WriteRegion(bw, region);

                // ---- EarcutRegions ----
                bw.Write(planargraph.EarcutRegions.Count);
                foreach (var er in planargraph.EarcutRegions)
                    WriteEarcutRegion(bw, er);

                // ---- Trailing marker (sanity check on read) ----
                bw.Write(MAGIC);
            }

            // Atomic-ish replace
            if (File.Exists(filePath)) File.Delete(filePath);
            File.Move(tmpPath, filePath);
        }

        // ---- Per-type writers for the Primitives ----
        private static void WritePrimitives(BinaryWriter bw, halfedge_store he)
        {
            bw.Write((byte)he.Kind);   // 0=Line, 1=Circle, 2=Ellipse, 3=Spline

            switch (he.Kind)
            {
                case PrimitiveKind.Line: WriteLine(bw, he); break;
                case PrimitiveKind.Circle: WriteCircle(bw, he); break;
                case PrimitiveKind.Ellipse: WriteEllipse(bw, he); break;
                case PrimitiveKind.Spline: WriteSpline(bw, he); break;
                // default:
                //    throw new InvalidOperationException($"Unknown PrimitiveKind: {he.Kind}");
            }

        }

        private static void WriteLine(BinaryWriter bw, halfedge_store he)
        {
            // Line-specific data: line_id, startPt, endPt
            bw.Write(he.Line.line_id); // Int
            bw.WriteVector2(he.Line.lineStartPt);
            bw.WriteVector2(he.Line.lineEndPt);

        }

        private static void WriteCircle(BinaryWriter bw, halfedge_store he)
        {
            // Circle-specific data: circle_id, centerPt, radius
            bw.Write(he.Circle.circle_id); // Int
            bw.WriteVector2(he.Circle.circleCenterPt);
            bw.Write(he.Circle.circleRadius); // double
            bw.Write(he.Circle.startAngle); // double
            bw.Write(he.Circle.endAngle); // double
            bw.Write(he.Circle.type); // Int 0 for full circle, 1 for arc
            bw.WriteVector2(he.Circle.arcStartPt); // Vector2
            bw.WriteVector2(he.Circle.arcEndPt); // Vector2

        }

        private static void WriteEllipse(BinaryWriter bw, halfedge_store he)
        {
            // Ellipse-specific data: ellipse_id, centerPt, majorAxisPt, minorAxisLength
            bw.Write(he.Ellipse.ellipse_id); // Int
            bw.WriteVector2(he.Ellipse.ellipseCenterPt);
            bw.Write(he.Ellipse.ellipseMajorAxis); // double
            bw.Write(he.Ellipse.ellipseMinorAxis); // double
            bw.Write(he.Ellipse.type);
            bw.Write(he.Ellipse.startParameter); // double
            bw.Write(he.Ellipse.endParameter); // double
            bw.WriteVector2(he.Ellipse.arcStartPt); // Vector2
            bw.WriteVector2(he.Ellipse.arcEndPt); // Vector2

        }

        private static void WriteSpline(BinaryWriter bw, halfedge_store he)
        {
            // Spline-specific data: spline_id, controlPoints, degree
            bw.Write(he.Spline.spline_id); // Int
            bw.Write(he.Spline.degree); // Int
            bw.WriteVector2List(he.Spline.controlPoints); // List<Vector2>
            bw.WriteDoubleList(he.Spline.weights); // List<double>
            bw.WriteDoubleList(he.Spline.knots); // List<double>
            bw.Write(he.Spline.isClosed); // bool
            bw.Write(he.Spline.isPeriodic); // bool
            bw.Write(he.Spline.isRational); // bool
            bw.WriteVector2(he.Spline.splinestartPt); // Vector2
            bw.WriteVector2(he.Spline.splineendPt); // Vector2
            bw.WriteVector2List(he.Spline.fitPoints); // List<Vector2>

        }

        private static void WriteHalfEdge(BinaryWriter bw, halfedge_store he)
        {
            bw.Write(he.HalfEdgeId);

           WritePrimitives(bw, he);

            bw.Write(he.startPtId);
            bw.Write(he.endPtId);

            bw.Write(he.StartParam);
            bw.Write(he.EndParam);

            bw.Write(he.Reversed);

            bw.Write(he.Length);

            bw.WriteVector2(he.StartPoint);
            bw.WriteVector2(he.EndPoint);

            bw.Write(he.NextHalfEdgeId);
            bw.Write(he.PrevHalfEdgeId);
            bw.Write(he.TwinHalfEdgeId);

            if(he.LeftRegion != null)
            {
                bw.Write(true);
                bw.Write(he.LeftRegion.RegionId);
            }
            else
            {
                bw.Write(false);
            }

            // WriteRegion(bw, he.LeftRegion);

        }

        private static void WriteRegion(BinaryWriter bw, region_store rg)
        {

            bw.Write(rg.RegionId);

            // OuterRing is a list of halfedges, but we only write their IDs to avoid duplication.
            bw.Write(rg.OuterRing.Count);
            foreach (var he in rg.OuterRing)
            {
                bw.Write(he.HalfEdgeId);
            }

            bw.WriteIntList(rg.OuterRingIds);
            bw.WriteVector2List(rg.OuterRingVertices);

            foreach(var innerRing in rg.InnerRings)
            {
                bw.Write(innerRing.Count);
                foreach (var he in innerRing)
                {
                    bw.Write(he.HalfEdgeId);
                }
            }


            // Write the parent region ID if it exists, otherwise write -1
            if (rg.Parent != null)
            {
                bw.Write(rg.Parent.RegionId);
            }
            else
            {
                bw.Write(-1); // Indicates no parent
            }


            // Write the children region IDs
            bw.Write(rg.Children.Count);
            if (rg.Children.Count   != 0)
            {
                foreach (var child in rg.Children)
                {
                    bw.Write(child.RegionId);
                }
            }

        }


        private static void WriteEarcutRegion(BinaryWriter bw, earcutregion_store er)
        {
            // TODO: replace with the real fields of earcutregion_store.
            throw new NotImplementedException("Fill in earcutregion_store serialization.");
        }



        //__________________________________________________________________________________________________________________
        //__________________________________________________________________________________________________________________
        public static planargraph_store import_FDM_surface(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("File not found", filePath);

            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var br = new BinaryReader(fs))
            {
                // ---- Header ----
                uint magic = br.ReadUInt32();
                if (magic != 0x504C4E52) // "PLNR"
                    throw new InvalidDataException("Not a planargraph file (bad magic).");

                int version = br.ReadInt32();
                if (version != 1)
                    throw new InvalidDataException($"Unsupported format version: {version}");

                var pg = new planargraph_store();

                // ---- NodePoints ----
                int nodeCount = br.ReadInt32();
                for (int i = 0; i < nodeCount; i++)
                {
                    int key = br.ReadInt32();
                    int pointId = br.ReadInt32();
                    Vector2 pt = br.ReadVector2();
                    var outgoing = br.ReadIntList();

                    var np = new planargraph_store.node_point_store(pointId, pt);
                    np.OutgoingHalfEdgesId = outgoing;
                    pg.NodePoints[key] = np;
                }

                // ---- HalfEdges ----
                int heCount = br.ReadInt32();
                for (int i = 0; i < heCount; i++)
                {
                    int key = br.ReadInt32();
                    pg.HalfEdges[key] = ReadHalfEdge(br);
                }

                // ---- Regions ----
                int regionCount = br.ReadInt32();
                pg.Regions = new List<region_store>(regionCount);
                for (int i = 0; i < regionCount; i++)
                    pg.Regions.Add(ReadRegion(br));

                // ---- EarcutRegions ----
                int earcutCount = br.ReadInt32();
                pg.EarcutRegions = new List<earcutregion_store>(earcutCount);
                for (int i = 0; i < earcutCount; i++)
                    pg.EarcutRegions.Add(ReadEarcutRegion(br));

                // ---- Trailing marker ----
                uint endMagic = br.ReadUInt32();
                if (endMagic != 0x504C4E52)
                    throw new InvalidDataException("File truncated or corrupted (bad end marker).");

                return pg;
            }
        }


        // ---- Per-type readers for the Primitives ----

        private static void ReadPrimitives(BinaryReader br, halfedge_store he)
        {
            he.Kind = (PrimitiveKind)br.ReadByte();

            switch (he.Kind)
            {
                case PrimitiveKind.Line: ReadLine(br, he); break;
                case PrimitiveKind.Circle: ReadCircle(br, he); break;
                case PrimitiveKind.Ellipse: ReadEllipse(br, he); break;
                case PrimitiveKind.Spline: ReadSpline(br, he); break;
                default:
                    throw new InvalidDataException($"Unknown PrimitiveKind in file.");
            }
        }

        private static void ReadLine(BinaryReader br, halfedge_store he)
        {
            var line = new line_store();            // adjust type name
            line.line_id = br.ReadInt32();
            line.lineStartPt = br.ReadVector2();
            line.lineEndPt = br.ReadVector2();
            he.Line = line;
        }

        private static void ReadCircle(BinaryReader br, halfedge_store he)
        {
            var c = new circle_store();             // adjust type name
            c.circle_id = br.ReadInt32();
            c.circleCenterPt = br.ReadVector2();
            c.circleRadius = br.ReadDouble();
            c.startAngle = br.ReadDouble();
            c.endAngle = br.ReadDouble();
            c.type = br.ReadInt32();
            c.arcStartPt = br.ReadVector2();
            c.arcEndPt = br.ReadVector2();
            he.Circle = c;
        }

        private static void ReadEllipse(BinaryReader br, halfedge_store he)
        {
            var e = new ellipse_store();            // adjust type name
            e.ellipse_id = br.ReadInt32();
            e.ellipseCenterPt = br.ReadVector2();
            e.ellipseMajorAxis = br.ReadDouble();
            e.ellipseMinorAxis = br.ReadDouble();
            e.type = br.ReadInt32();
            e.startParameter = br.ReadDouble();
            e.endParameter = br.ReadDouble();
            e.arcStartPt = br.ReadVector2();
            e.arcEndPt = br.ReadVector2();
            he.Ellipse = e;
        }

        private static void ReadSpline(BinaryReader br, halfedge_store he)
        {
            var s = new spline_store();             // adjust type name
            s.spline_id = br.ReadInt32();
            s.degree = br.ReadInt32();
            s.controlPoints = br.ReadVector2List();
            s.weights = br.ReadDoubleList();
            s.knots = br.ReadDoubleList();
            s.isClosed = br.ReadBoolean();
            s.isPeriodic = br.ReadBoolean();
            s.isRational = br.ReadBoolean();
            s.splinestartPt = br.ReadVector2();
            s.splineendPt = br.ReadVector2();
            s.fitPoints = br.ReadVector2List();
            he.Spline = s;
        }

        // ---- Per-type readers ----

        private static halfedge_store ReadHalfEdge(BinaryReader br)
        {
            var he = new halfedge_store();

            he.HalfEdgeId = br.ReadInt32();

            ReadPrimitives(br, he);

            he.startPtId = br.ReadInt32();
            he.endPtId = br.ReadInt32();

            he.StartParam = br.ReadSingle();   // <-- confirm float vs double
            he.EndParam = br.ReadSingle();   // <-- confirm float vs double

            he.Reversed = br.ReadBoolean();

            he.Length = br.ReadSingle();       // <-- confirm float vs double

            he.StartPoint = br.ReadVector2();
            he.EndPoint = br.ReadVector2();

            he.NextHalfEdgeId = br.ReadInt32();
            he.PrevHalfEdgeId = br.ReadInt32();
            he.TwinHalfEdgeId = br.ReadInt32();

            bool hasLeftRegion = br.ReadBoolean();
            if (hasLeftRegion)
            {
                int regionId = br.ReadInt32();
                // he.LeftRegionId = regionId;    // store ID here; resolve after all regions are read
            }
            else
            {
                he.LeftRegion = null;          // or null, depending on your type
            }

            return he;
        }

        private static region_store ReadRegion(BinaryReader br)
        {
            region_store rg = new region_store();

            rg.RegionId = br.ReadInt32();

            int outerCount = br.ReadInt32();
            var outerIds = new List<int>(outerCount);
            for (int i = 0; i < outerCount; i++)
                outerIds.Add(br.ReadInt32());

            // --- OuterRingIds (if you still write it; see bug 3) ---
            var outerRingIds = br.ReadIntList();

            // --- OuterRingVertices ---
            var outerRingVerts = br.ReadVector2List();

            // --- Inner rings ---
            int innerRingCount = br.ReadInt32();
            var innerRings = new List<List<int>>(innerRingCount);
            for (int i = 0; i < innerRingCount; i++)
            {
                int heCount = br.ReadInt32();
                var ring = new List<int>(heCount);
                for (int j = 0; j < heCount; j++)
                    ring.Add(br.ReadInt32());
                innerRings.Add(ring);
            }

            // --- Parent / Children (IDs only) ---
            int parentId = br.ReadInt32();

            int childCount = br.ReadInt32();
            var childIds = new List<int>(childCount);
            for (int i = 0; i < childCount; i++)
                childIds.Add(br.ReadInt32());



            throw new NotImplementedException();
        }

        private static earcutregion_store ReadEarcutRegion(BinaryReader br)
        {
            throw new NotImplementedException();
        }


    }
}
