using OpenTK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface_ver2.src.model_store.model_objects.Geometry_Primitives
{
    public class LineStore
    {
        public int LineId { get; private set; }

        public Vector2 LineStartPt { get; private set; }

        public Vector2 LineEndPt { get; private set; }


        public LineStore(int lineId, Vector2 startPt, Vector2 endPt)
        {
            LineId = lineId;
            LineStartPt = startPt;
            LineEndPt = endPt;
        }


        public Vector2 GetLinePoint(double t)
        {
            // Linear interpolation between start and end points
            double x = LineStartPt.X + (LineEndPt.X - LineStartPt.X) * t;
            double y = LineStartPt.Y + (LineEndPt.Y - LineStartPt.Y) * t;
            return new Vector2((float)x, (float)y);

        }

        public Vector2 GetLineDerivative()
        {
            // Get the derivative (tangent vector) of the line, which is constant along the line
            Vector2 tangent = LineEndPt - LineStartPt;
            float length = tangent.Length;
            return length < 1e-12 ? new Vector2(0, 0) : tangent / length;
        }

    }

}
