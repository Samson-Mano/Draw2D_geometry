using OpenTK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface_ver2.src.model_store.model_objects.Geometry_Primitives
{

    public class CircleStore
    {
        public int CircleId { get; private set; }

        public Vector2 CircleCenterPt { get; private set; }

        public double CircleRadius { get; private set; }

        // Note : startAngle and endAngle are in radians, measured counter-clockwise from the positive X-axis.
        // For a full circle, startAngle = 0 and endAngle = 2π.
        public double StartAngle { get; private set; }// radians, CCW from +X, [0, 2π)
        public double EndAngle { get; private set; } // radians, CCW from +X, [0, 2π)
        public ArcType CurveType { get; private set; } // 0 for circle, 1 for circular arc


        public CircleStore(int circleId, Vector2 centerPt, double radius, double startAngle, double endAngle, ArcType curveType)
        {
            CircleId = circleId;
            CircleCenterPt = centerPt;
            CircleRadius = radius;
            StartAngle = startAngle;
            EndAngle = endAngle;
            CurveType = curveType;
        }


        // P(θ), θ in radians
        public Vector2 GetCirclePoint(double angle)
        {
            double x = CircleCenterPt.X + CircleRadius * Math.Cos(angle);
            double y = CircleCenterPt.Y + CircleRadius * Math.Sin(angle);
            return new Vector2((float)x, (float)y);
        }

        // dP/dθ, unnormalized. Not the unit tangent.
        public Vector2 GetCircleDerivative(double angle)
        {
            double dx = -CircleRadius * Math.Sin(angle);
            double dy = CircleRadius * Math.Cos(angle);
            return new Vector2((float)dx, (float)dy);
        }

        // d²P/dθ², unnormalized.
        public Vector2 GetCircleSecondDerivative(double angle)
        {
            double ddx = -CircleRadius * Math.Cos(angle);
            double ddy = -CircleRadius * Math.Sin(angle);
            return new Vector2((float)ddx, (float)ddy);
        }

        // Arc length of the sweep [startAngle, endAngle] in CCW direction.
        // For a full circle (type == 0), this is 2πr.
        public double GetArcLength(double fromAngle, double toAngle)
        {
            double sweep = PrimitiveUtils.CCWSweep(fromAngle, toAngle);
            return CircleRadius * sweep;
        }

        // Keep this for code that wants the unit tangent directly; it's just
        // GetCircleDerivative normalized. Useful in tests.
        public Vector2 GetCircleTangent(double angle)
        {
            Vector2 d = GetCircleDerivative(angle);
            double len = Math.Sqrt(d.X * d.X + d.Y * d.Y);
            return len < 1e-12 ? new Vector2(0, 0) : new Vector2((float)(d.X / len), (float)(d.Y / len));
        }


    }

}
