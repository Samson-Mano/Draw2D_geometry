using dxf_to_surface.src.global_variables;
using MathNet.Numerics;
using OpenTK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using static System.Windows.Forms.LinkLabel;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace dxf_to_surface.src.model_store.drawing_objects
{
    public static class IntersectionSplitting
    {

        private static Vector2 geom_center;
        private static float model_scale;

        const double PT_TOL = 1e-3;

        public static void Intersection_and_Splitting(ref linelist_store line_data,
            ref circlelist_store circle_data, ref ellipselist_store ellipse_data,
            ref splinelist_store spline_data, Vector2 geometry_center, double model_scale_factor)
        {

            // Scale the model to 100 x 100 units for intersection and splitting
            geom_center = geometry_center;
            model_scale = (float)model_scale_factor;

            // Check if the splines self intersect and remove them from the spline data if they do
            // // Self-intersecting splines are not supported
            // Remove_selfintersecting_splines(ref spline_data);

            // Perform intersection and splitting for lines, circles, and ellipses
            // Hierarchy 1: Line-Line, Line-Circle, Line-Ellipse
            Line_Line_Intersection_and_Splitting(ref line_data);
            Line_Circle_Intersection_and_Splitting(ref line_data, ref circle_data);
            Line_Ellipse_Intersection_and_Splitting(ref line_data, ref ellipse_data);
            // Line_Spline_Intersection_and_Splitting(ref line_data, ref spline_data);

            // Hierarchy 2: Circle-Circle, Circle-Ellipse
            Circle_Circle_Intersection_and_Splitting(ref circle_data);
            Circle_Ellipse_Intersection_and_Splitting(ref circle_data, ref ellipse_data);

            // Hierarchy 3: Ellipse-Ellipse
            Ellipse_Ellipse_Intersection_and_Splitting(ref ellipse_data);

        }


        public static void Remove_selfintersecting_splines(ref splinelist_store spline_data)
        {
            // Check if the splines self intersect
            List<int> selfIntersectingSplineIds = new List<int>();

            foreach (spline_store spline in spline_data.splineMap.Values)
            {
                if (DoesSplineSelfIntersect(spline.degree, spline.isPeriodic, 
                    spline.isRational, spline.weights, spline.knots, spline.controlPoints))
                {
                    selfIntersectingSplineIds.Add(spline.spline_id);
                }
            }

            // Remove self-intersecting splines from the spline data
            foreach (int splineId in selfIntersectingSplineIds)
            {
                spline_data.remove_spline(splineId);
            }
        }


        public static void Line_Line_Intersection_and_Splitting(ref linelist_store line_data)
        {
            // Perform line-line intersection and splitting
            // Line - Line Intersection and Splitting

            // Dictionary to store line ids and their corresponding intersecting param t values
            Dictionary<int, List<(double tSelf, double tOther, Vector2 point)>> line_intersections =
                new Dictionary<int, List<(double tSelf, double tOther, Vector2 point)>>();

            // Create a list of lines to process
            foreach (line_store line in line_data.lineMap.Values)
            {
                line_intersections[line.line_id] = new List<(double tSelf, double tOther, Vector2 point)>();
            }


            for (int i = 0; i < line_data.lineMap.Count; i++)
            {
                line_store line1 = line_data.lineMap.ElementAt(i).Value;

                for (int j = i + 1; j < line_data.lineMap.Count; j++)
                {
                    line_store line2 = line_data.lineMap.ElementAt(j).Value;

                    Vector2 line1_StartPt = (line1.lineStartPt - geom_center) * model_scale;
                    Vector2 line1_EndPt = (line1.lineEndPt - geom_center) * model_scale;
                    Vector2 line2_StartPt = (line2.lineStartPt - geom_center) * model_scale;
                    Vector2 line2_EndPt = (line2.lineEndPt - geom_center) * model_scale;

                    GetLineLineIntersectionParameters(line1_StartPt, line1_EndPt,
                                                 line2_StartPt, line2_EndPt,
                                                 out List<double> t1, out List<double> t2,
                                                 out List<Vector2> pts, PT_TOL);

                    for (int k = 0; k < t1.Count; k++)
                    {

                        (double t1, double t2, Vector2 point) hit_line1 = (t1[k], t2[k], (pts[k] * (1.0f / model_scale) + geom_center));

                        // For line1, tSelf = t1[k]; for line2, tSelf = t2[k].
                        if (Math.Abs(hit_line1.t1) > PT_TOL && Math.Abs(hit_line1.t1 - 1.0) > PT_TOL)
                        {
                            line_intersections[line1.line_id].Add(hit_line1);
                        }

                        (double t1, double t2, Vector2 point) hit_line2 = (t2[k], t1[k], (pts[k] * (1.0f / model_scale) + geom_center));

                        if (Math.Abs(hit_line2.t1) > PT_TOL && Math.Abs(hit_line2.t1 - 1.0) > PT_TOL)
                        {
                            line_intersections[line2.line_id].Add(hit_line2);
                        }
                    }
                }
            }


            // Split each line at its hits.
            List<line_store> new_lines = new List<line_store>();

            foreach (var kvp in line_intersections)
            {
                int lineId = kvp.Key;
                List<(double tSelf, double tOther, Vector2 point)> line_intersection_data = kvp.Value;

                // Skip processing if there are no intersections for this line
                if (line_intersection_data.Count == 0) continue;


                line_intersection_data.Sort((a, b) => a.tSelf.CompareTo(b.tSelf));

                // Dedupe near-duplicate tLine within PT_TOL-equivalent in t space.
                line_intersection_data = DedupeByKey(line_intersection_data, h => h.tParam1, tol: PT_TOL);

                // Get the original line
                line_store originalLine = line_data.lineMap[lineId];
                Vector2 startPt = originalLine.lineStartPt;

                foreach (var (tSelf, tOther, pt) in line_intersection_data)
                {
                    new_lines.Add(new line_store
                    {
                        line_id = 0,
                        lineStartPt = startPt,
                        lineEndPt = pt
                    });
                    startPt = pt;
                }

                new_lines.Add(new line_store
                {
                    line_id = 0,
                    lineStartPt = startPt,
                    lineEndPt = originalLine.lineEndPt
                });
            }

            // Remove the original lines that were split (one removal per line).
            foreach (var kvp in line_intersections)
            {
                if (kvp.Value.Count > 0)
                {
                    int lineId = kvp.Key;
                    line_data.remove_line(lineId);
                }
            }


            // Re-add pieces with fresh ids.
            HashSet<int> line_id_list = new HashSet<int>(line_data.lineMap.Keys);
            foreach (var newLine in new_lines)
            {
                int newId = GetUniqueId(line_id_list);
                line_data.add_line(newId, newLine.lineStartPt, newLine.lineEndPt);
            }

        }


        public static void Line_Circle_Intersection_and_Splitting(ref linelist_store line_data, ref circlelist_store circle_data)
        {
            // Perform line-circle intersection and splitting
            // Line - Circle Intersection and Splitting

            // Dictionary to store line id, circle id and their corresponding intersecting param t values
            Dictionary<int, List<(double tLine, double tCircle, Vector2 point)>> linecircle_intersections =
                new Dictionary<int, List<(double tLine, double tCircle, Vector2 point)>>();

            Dictionary<int, List<(double tLine, double tCircle, Vector2 point)>> circleline_intersections =
                new Dictionary<int, List<(double tLine, double tCircle, Vector2 point)>>();


            // Create a list of lines to process
            foreach (line_store line in line_data.lineMap.Values)
            {
                linecircle_intersections[line.line_id] = new List<(double tLine, double tCircle, Vector2 point)>();
            }
            // Create a list of circles to process
            foreach (circle_store circle in circle_data.circleMap.Values)
            {
                circleline_intersections[circle.circle_id] = new List<(double tLine, double tCircle, Vector2 point)>();
            }


            for (int i = 0; i < line_data.lineMap.Count; i++)
            {
                line_store line = line_data.lineMap.ElementAt(i).Value;

                for (int j = 0; j < circle_data.circleMap.Count; j++)
                {
                    circle_store circle = circle_data.circleMap.ElementAt(j).Value;

                    List<double> line_intersection_param_t = new List<double>();
                    List<double> circle_intersection_param_t = new List<double>();
                    List<Vector2> intersection_points = new List<Vector2>();


                    Vector2 line_StartPt = (line.lineStartPt - geom_center) * model_scale;
                    Vector2 line_EndPt = (line.lineEndPt - geom_center) * model_scale;
                    Vector2 Circle_CenterPt = (circle.circleCenterPt - geom_center) * model_scale;
                    float Circle_Radius = (float)(circle.circleRadius * model_scale);


                    GetLineCircleIntersectionParameters(line_StartPt, line_EndPt, 
                        Circle_CenterPt, Circle_Radius, 
                        (float)circle.startAngle, (float)circle.endAngle,
                        out line_intersection_param_t, out circle_intersection_param_t, out intersection_points, PT_TOL);


                    for (int k = 0; k < line_intersection_param_t.Count; k++)
                    {
                        (double tLine, double tCircle, Vector2 point) hit =
                            (line_intersection_param_t[k], circle_intersection_param_t[k], 
                            (intersection_points[k]* (1.0f / model_scale)) + geom_center);

                        if (Math.Abs(hit.tLine) > PT_TOL && Math.Abs(hit.tLine - 1.0) > PT_TOL)
                        {
                            linecircle_intersections[line.line_id].Add(hit);
                        }

                        if(Math.Abs(hit.tCircle - circle.startAngle) > PT_TOL && 
                            Math.Abs(hit.tCircle - circle.endAngle) > PT_TOL)
                        {
                            circleline_intersections[circle.circle_id].Add(hit);
                        }
                    }

                }
            }


            // Create a new list to hold the split lines
            List<line_store> new_lines = new List<line_store>();

            foreach (var kvp in linecircle_intersections)
            {
                int lineId = kvp.Key;
                List<(double tLine, double tCircle, Vector2 point)> line_intersection_data = kvp.Value;

                // Skip processing if there are no intersections for this line
                if (line_intersection_data.Count == 0) continue;


                line_intersection_data.Sort((a, b) => a.tLine.CompareTo(b.tLine));

                // Dedupe near-duplicate tLine within PT_TOL-equivalent in t space.
                line_intersection_data = DedupeByKey(line_intersection_data, h => h.tParam1, tol: PT_TOL);


                // Get the original line
                line_store originalLine = line_data.lineMap[lineId];

                Vector2 startPt = originalLine.lineStartPt;
                double currentT = 0.0;

                foreach (var (tLine, tCircle, pt) in line_intersection_data)
                {
                    // Create a new line segment from startPt to pt
                    line_store newLine = new line_store
                    {
                        line_id = 0,
                        lineStartPt = startPt,
                        lineEndPt = pt
                    };
                    new_lines.Add(newLine);

                    // Update startPt for the next segment
                    startPt = pt;
                    currentT = tLine;
                }

                // Add the last line segment from the last intersection point to the original line's end point
                line_store lastLine = new line_store
                {
                    line_id = 0,
                    lineStartPt = startPt,
                    lineEndPt = originalLine.lineEndPt
                };
                new_lines.Add(lastLine);
            }


            // Create a new list to hold the split circles
            List<circle_store> new_circles = new List<circle_store>();

            foreach (var kvp in circleline_intersections)
            {
                int circleId = kvp.Key;
                List<(double tLine, double tCircle, Vector2 point)> circle_intersection_data = kvp.Value;

                // Skip processing if there are no intersections for this circle    
                if (circle_intersection_data.Count == 0) continue;

                circle_intersection_data.Sort((a, b) => a.tCircle.CompareTo(b.tCircle));

                // Dedupe near-duplicate tLine within PT_TOL-equivalent in t space.
                circle_intersection_data = DedupeByKey(circle_intersection_data, h => h.tParam2, tol: PT_TOL);

                // Get the original circle
                circle_store originalcircle = circle_data.circleMap[circleId];

                double StartAngle = originalcircle.startAngle;

                if(originalcircle.type == 0)
                {
                    // Full circle, split into segments based on intersection points
                    if (circle_intersection_data.Count == 1)
                    {
                        // Intersection at one point, split into two arcs
                        var (tLine, tCircle, pt) = circle_intersection_data[0];

                        double endAngle1 = tCircle + Math.PI;
                        // Create the first circular arc segment from tCircle to endAngle1
                        circle_store newCircle1 = new circle_store
                        {
                            circle_id = 0,
                            circleCenterPt = originalcircle.circleCenterPt,
                            circleRadius = originalcircle.circleRadius,
                            startAngle = tCircle,
                            endAngle = endAngle1,
                            type = 1
                        };
                        new_circles.Add(newCircle1);

                        // Create the second circular arc segment from endAngle1 to tCircle
                        circle_store newCircle2 = new circle_store
                        {
                            circle_id = 0,
                            circleCenterPt = originalcircle.circleCenterPt,
                            circleRadius = originalcircle.circleRadius,
                            startAngle = endAngle1,
                            endAngle = tCircle,
                            type = 1
                        };
                        new_circles.Add(newCircle2);
                    }
                    else
                    {
                        var (tLine1, tCircle1, pt1) = circle_intersection_data[0];
                        StartAngle = tCircle1;

                        for (int i = 1; i < circle_intersection_data.Count; i++)
                        {
                            var (tLine2, tCircle2, pt2) = circle_intersection_data[i];

                            // Create a new circular arc segment from startAngle to tCircle
                            circle_store newCircle = new circle_store
                            {
                                circle_id = 0,
                                circleCenterPt = originalcircle.circleCenterPt,
                                circleRadius = originalcircle.circleRadius,
                                startAngle = StartAngle,
                                endAngle = tCircle2,
                                type = 1
                            };
                            new_circles.Add(newCircle);
                            // Update startAngle for the next segment
                            StartAngle = tCircle2;
                        }

                        // Last segment from last intersection point to first intersection point
                        circle_store lastCircle = new circle_store
                        {
                            circle_id = 0,
                            circleCenterPt = originalcircle.circleCenterPt,
                            circleRadius = originalcircle.circleRadius,
                            startAngle = StartAngle,
                            endAngle = tCircle1,
                            type = 1
                        };
                        new_circles.Add(lastCircle);
                    }

                }
                else if (originalcircle.type == 1)
                {
                    // Circular arc, split into segments based on intersection points

                    foreach (var (tLine, tCircle, pt) in circle_intersection_data)
                    {
                        // Create a new circular arc segment from startAngle to EndAngle
                        circle_store newCircle = new circle_store
                        {
                            circle_id = 0,
                            circleCenterPt = originalcircle.circleCenterPt,
                            circleRadius = originalcircle.circleRadius,
                            startAngle = StartAngle,
                            endAngle = tCircle,
                            type = 1
                        };
                        new_circles.Add(newCircle);

                        // Update startAngle for the next segment
                        StartAngle = tCircle;
                    }

                    // Add the last circular arc segment from the last intersection point to the original circle's end angle
                    circle_store lastCircle = new circle_store
                    {
                        circle_id = 0,
                        circleCenterPt = originalcircle.circleCenterPt,
                        circleRadius = originalcircle.circleRadius,
                        startAngle = StartAngle,
                        endAngle = originalcircle.endAngle,
                        type = 1
                    };
                    new_circles.Add(lastCircle);

                }

            }


            // Remove the original lines that have been split from the line data
            foreach (var kvp in linecircle_intersections)
            {
                if (kvp.Value.Count > 0)    
                {
                    int lineId = kvp.Key;
                    line_data.remove_line(lineId);
                }
            }


            // Remove the original circles that have been split from the circle data
            foreach (var kvp in circleline_intersections)
            {
                if (kvp.Value.Count > 0)    
                {
                    int circleId = kvp.Key;
                    circle_data.remove_circle(circleId);
                }
            }

            // Re-add pieces with fresh ids.
            HashSet<int> line_id_list = new HashSet<int>(line_data.lineMap.Keys);
            HashSet<int> circle_id_list = new HashSet<int>(circle_data.circleMap.Keys);

            // Add the new split lines
            foreach (var newLine in new_lines)
            {
                int LineId = GetUniqueId(line_id_list);
                line_data.add_line(LineId, newLine.lineStartPt, newLine.lineEndPt);
            }

            // Add the new split circles
            foreach (var newCircle in new_circles)
            {
                int CircleId = GetUniqueId(circle_id_list);
                circle_data.add_circle(CircleId, newCircle.circleCenterPt, newCircle.circleRadius,
                    newCircle.startAngle, newCircle.endAngle, newCircle.type);
            }

        }


        public static void Line_Ellipse_Intersection_and_Splitting(ref linelist_store line_data, ref ellipselist_store ellipse_data)
        {
            // Perform line-ellipse intersection and splitting
            // Line - Ellipse Intersection and Splitting

            // Dictionary to store line id, ellipse id and their corresponding intersecting param t values
            Dictionary<int, List<(double tLine, double tEllipse, Vector2 point)>> lineellipse_intersections =
                new Dictionary<int, List<(double tLine, double tEllipse, Vector2 point)>>();

            Dictionary<int, List<(double tLine, double tEllipse, Vector2 point)>> ellipseline_intersections =
                new Dictionary<int, List<(double tLine, double tEllipse, Vector2 point)>>();


            // Create a list of lines to process
            foreach (line_store line in line_data.lineMap.Values)
            {
                lineellipse_intersections[line.line_id] = new List<(double tLine, double tEllipse, Vector2 point)>();
            }
            // Create a list of ellipses to process
            foreach (ellipse_store ellipse in ellipse_data.ellipseMap.Values)
            {
                ellipseline_intersections[ellipse.ellipse_id] = new List<(double tLine, double tEllipse, Vector2 point)>();
            }


            for (int i = 0; i < line_data.lineMap.Count; i++)
            {
                line_store line = line_data.lineMap.ElementAt(i).Value;

                for (int j = 0; j < ellipse_data.ellipseMap.Count; j++)
                {
                    ellipse_store ellipse = ellipse_data.ellipseMap.ElementAt(j).Value;

                    List<double> line_intersection_param_t = new List<double>();
                    List<double> ellipse_intersection_param_t = new List<double>();
                    List<Vector2> intersection_points = new List<Vector2>();


                    Vector2 line_StartPt = (line.lineStartPt - geom_center) * model_scale;
                    Vector2 line_EndPt = (line.lineEndPt - geom_center) * model_scale;
                    Vector2 ellipse_CenterPt = (ellipse.ellipseCenterPt - geom_center) * model_scale;
                    float ellipse_MajorAxis = (float)(ellipse.ellipseMajorAxis * model_scale);
                    float ellipse_MinorAxis = (float)(ellipse.ellipseMinorAxis * model_scale);


                    GetLineEllipseIntersectionParameters(line_StartPt, line_EndPt,
                        ellipse_CenterPt, ellipse_MajorAxis, 
                        ellipse_MinorAxis, (float)ellipse.ellipseRotationAngle,
                        (float)ellipse.startParameter, (float)ellipse.endParameter,
                        out line_intersection_param_t, out ellipse_intersection_param_t, out intersection_points, PT_TOL);


                    for (int k = 0; k < line_intersection_param_t.Count; k++)
                    {
                        (double tLine, double tEllipse, Vector2 point) hit =
                            (line_intersection_param_t[k], ellipse_intersection_param_t[k], 
                            (intersection_points[k] * (1.0f / model_scale)) + geom_center);

                        if (Math.Abs(hit.tLine) > PT_TOL && Math.Abs(hit.tLine - 1.0) > PT_TOL)
                        {
                            lineellipse_intersections[line.line_id].Add(hit);
                        }

                        if (Math.Abs(hit.tEllipse - ellipse.startParameter) > PT_TOL && 
                            Math.Abs(hit.tEllipse - ellipse.endParameter) > PT_TOL)
                        {
                            ellipseline_intersections[ellipse.ellipse_id].Add(hit);
                        }
                    }

                }
            }

            // Create a new list to hold the split lines
            List<line_store> new_lines = new List<line_store>();

            foreach (var kvp in lineellipse_intersections)
            {
                int lineId = kvp.Key;
                List<(double tLine, double tEllipse, Vector2 point)> line_intersection_data = kvp.Value;

                // Skip processing if there are no intersections for this line    
                if (line_intersection_data.Count == 0) continue;


                line_intersection_data.Sort((a, b) => a.tLine.CompareTo(b.tLine));

                // Dedupe near-duplicate tLine within PT_TOL-equivalent in t space.
                line_intersection_data = DedupeByKey(line_intersection_data, h => h.tParam1, tol: PT_TOL);


                // Get the original line
                line_store originalLine = line_data.lineMap[lineId];

                Vector2 startPt = originalLine.lineStartPt;
                double currentT = 0.0;

                foreach (var (tLine, tEllipse, pt) in line_intersection_data)
                {
                    // Create a new line segment from startPt to pt
                    line_store newLine = new line_store
                    {
                        line_id = 0,
                        lineStartPt = startPt,
                        lineEndPt = pt
                    };
                    new_lines.Add(newLine);

                    // Update startPt for the next segment
                    startPt = pt;
                    currentT = tLine;
                }

                // Add the last line segment from the last intersection point to the original line's end point
                line_store lastLine = new line_store
                {
                    line_id = 0,
                    lineStartPt = startPt,
                    lineEndPt = originalLine.lineEndPt
                };
                new_lines.Add(lastLine);
            }

            // Create a new list to hold the split ellipses
            List<ellipse_store> new_ellipses = new List<ellipse_store>();

            foreach (var kvp in ellipseline_intersections)
            {
                int ellipseId = kvp.Key;
                List<(double tLine, double tEllipse, Vector2 point)> ellipse_intersection_data = kvp.Value;

                // Skip processing if there are no intersections for this ellipse    
                if (ellipse_intersection_data.Count == 0) continue;


                ellipse_intersection_data.Sort((a, b) => a.tEllipse.CompareTo(b.tEllipse));

                // Dedupe near-duplicate tLine within PT_TOL-equivalent in t space.
                ellipse_intersection_data = DedupeByKey(ellipse_intersection_data, h => h.tParam2, tol: PT_TOL);

                // Get the original ellipse
                ellipse_store originalellipse = ellipse_data.ellipseMap[ellipseId];

                double StartAngle = originalellipse.startParameter;

                if (originalellipse.type == 0)
                {
                    // Full ellipse, split into segments based on intersection points
                    if (ellipse_intersection_data.Count == 1)
                    {
                        // Intersection at one point, split into two elliptical arcs
                        var (tLine, tEllipse, pt) = ellipse_intersection_data[0];

                        double endAngle1 = tEllipse + Math.PI;
                        // Create the first elliptical arc segment from tEllipse to endAngle1
                        ellipse_store newEllipse1 = new ellipse_store
                        {
                            ellipse_id = 0,
                            ellipseCenterPt = originalellipse.ellipseCenterPt,
                            ellipseMajorAxis = originalellipse.ellipseMajorAxis,
                            ellipseMinorAxis = originalellipse.ellipseMinorAxis,
                            ellipseRotationAngle = originalellipse.ellipseRotationAngle,
                            startParameter = tEllipse,
                            endParameter = endAngle1,
                            type = 1
                        };
                        new_ellipses.Add(newEllipse1);

                        // Create the second elliptical arc segment from endAngle1 to tEllipse
                        ellipse_store newEllipse2 = new ellipse_store
                        {
                            ellipse_id = 0,
                            ellipseCenterPt = originalellipse.ellipseCenterPt,
                            ellipseMajorAxis = originalellipse.ellipseMajorAxis,
                            ellipseMinorAxis = originalellipse.ellipseMinorAxis,
                            ellipseRotationAngle = originalellipse.ellipseRotationAngle,
                            startParameter = endAngle1,
                            endParameter = tEllipse,
                            type = 1
                        };
                        new_ellipses.Add(newEllipse2);

                    }
                    else
                    {
                        var (tLine1, tEllipse1, pt1) = ellipse_intersection_data[0];
                        StartAngle = tEllipse1;

                        for (int i = 1; i< ellipse_intersection_data.Count; i++)
                        {
                            var (tLine2, tEllipse2, pt2) = ellipse_intersection_data[i];

                            // Create a new elliptical arc segment from startAngle to tEllipse2
                            ellipse_store newEllipse = new ellipse_store
                            {
                                ellipse_id = 0,
                                ellipseCenterPt = originalellipse.ellipseCenterPt,
                                ellipseMajorAxis = originalellipse.ellipseMajorAxis,
                                ellipseMinorAxis = originalellipse.ellipseMinorAxis,
                                ellipseRotationAngle = originalellipse.ellipseRotationAngle,
                                startParameter = StartAngle,
                                endParameter = tEllipse2,
                                type = 1
                            };
                            new_ellipses.Add(newEllipse);

                            // Update startAngle for the next segment
                            StartAngle = tEllipse2;
                        }

                        // Last segment from last intersection point to first intersection point
                        ellipse_store lastEllipse = new ellipse_store
                        {
                            ellipse_id = 0,
                            ellipseCenterPt = originalellipse.ellipseCenterPt,
                            ellipseMajorAxis = originalellipse.ellipseMajorAxis,
                            ellipseMinorAxis = originalellipse.ellipseMinorAxis,
                            ellipseRotationAngle = originalellipse.ellipseRotationAngle,
                            startParameter = StartAngle,
                            endParameter = tEllipse1,
                            type = 1
                        };
                        new_ellipses.Add(lastEllipse);
                    }

                }
                else if (originalellipse.type == 1)
                {
                    // Elliptical arc, split into segments based on intersection points

                    foreach (var (tLine, tEllipse, pt) in ellipse_intersection_data)
                    {
                        // Create a new circular arc segment from startAngle to EndAngle
                        ellipse_store newEllipse = new ellipse_store
                        {
                            ellipse_id = 0,
                            ellipseCenterPt = originalellipse.ellipseCenterPt,
                            ellipseMajorAxis = originalellipse.ellipseMajorAxis,
                            ellipseMinorAxis = originalellipse.ellipseMinorAxis,
                            ellipseRotationAngle = originalellipse.ellipseRotationAngle,
                            startParameter = StartAngle,
                            endParameter = tEllipse,
                            type = 1
                        };
                        new_ellipses.Add(newEllipse);

                        // Update startAngle for the next segment
                        StartAngle = tEllipse;
                    }

                    // Add the last circular arc segment from the last intersection point to the original circle's end angle
                    ellipse_store lastEllipse = new ellipse_store
                    {
                        ellipse_id = 0,
                        ellipseCenterPt = originalellipse.ellipseCenterPt,
                        ellipseMajorAxis = originalellipse.ellipseMajorAxis,
                        ellipseMinorAxis = originalellipse.ellipseMinorAxis,
                        ellipseRotationAngle = originalellipse.ellipseRotationAngle,
                        startParameter = StartAngle,
                        endParameter = originalellipse.endParameter,
                        type = 1
                    };
                    new_ellipses.Add(lastEllipse);

                }

            }



            // Remove the original lines that have been split from the line data
            foreach (var kvp in lineellipse_intersections)
            {
                if(kvp.Value.Count > 0)
                {
                    int lineId = kvp.Key;
                    line_data.remove_line(lineId);
                }
            }


            // Remove the original ellipses that have been split from the ellipse data
            foreach (var kvp in ellipseline_intersections)
            {
                if(kvp.Value.Count > 0)
                {
                    int ellipseId = kvp.Key;
                    ellipse_data.remove_ellipse(ellipseId);
                }
            }


            // Re-add pieces with fresh ids.
            HashSet<int> line_id_list = new HashSet<int>(line_data.lineMap.Keys);
            HashSet<int> ellipse_id_list = new HashSet<int>(ellipse_data.ellipseMap.Keys);

            // Add the new split lines
            foreach (var newLine in new_lines)
            {
                int LineId = GetUniqueId(line_id_list);
                line_data.add_line(LineId, newLine.lineStartPt, newLine.lineEndPt);
            }

            // Add the new split ellipses
            foreach (var newEllipse in new_ellipses)
            {
                int EllipseId = GetUniqueId(ellipse_id_list);
                ellipse_data.add_ellipse(EllipseId, newEllipse.ellipseCenterPt, newEllipse.ellipseMajorAxis, newEllipse.ellipseMinorAxis,
                    newEllipse.ellipseRotationAngle, newEllipse.type, newEllipse.startParameter, newEllipse.endParameter);
            }

        }


        public static void Line_Spline_Intersection_and_Splitting(ref linelist_store line_data, ref splinelist_store spline_data)
        {
            // Perform line-spline intersection and splitting
            // Line - Spline Intersection and Splitting
            // Dictionary to store line id, spline id and their corresponding intersecting param t values
            Dictionary<int, List<(double tLine, double tSpline, Vector2 point)>> linespline_intersections = 
                new Dictionary<int, List<(double tLine, double tSpline, Vector2 point)>>();

            Dictionary<int, List<(double tLine, double tSpline, Vector2 point)>> splineline_intersections = 
                new Dictionary<int, List<(double tLine, double tSpline, Vector2 point)>>();


            // Create a list of lines to process
            foreach (line_store line in line_data.lineMap.Values)
            {
                linespline_intersections[line.line_id] = new List<(double tLine, double tSpline, Vector2 point)>();
            }
            // Create a list of splines to process
            foreach (spline_store spline in spline_data.splineMap.Values)
            {
                splineline_intersections[spline.spline_id] = new List<(double tLine, double tSpline, Vector2 point)>();
            }



            // Get all the intersection parameter t for line and splines
            for(int i = 0; i < line_data.lineMap.Count; i++)
            {
                line_store line = line_data.lineMap.ElementAt(i).Value;

                for (int j = 0; j < spline_data.splineMap.Count; j++)
                {
                    spline_store spline = spline_data.splineMap.ElementAt(j).Value;

                    List<double> line_intersection_param_t = new List<double>();
                    List<double> spline_intersection_param_t = new List<double>();
                    List<Vector2> intersection_points = new List<Vector2>();

                    // int degree, bool isPeriodic, bool isRational,
                    // List<double> weights, List< double > knots,
                    // List<Vector2> controlPoints

                    GetLineSplineIntersectionParameters(line.lineStartPt, line.lineEndPt,
                                spline.degree, spline.isPeriodic,
                            spline.isRational, spline.weights, spline.knots, spline.controlPoints,
                                out line_intersection_param_t, out spline_intersection_param_t, out intersection_points);

                    for (int k = 0; k < line_intersection_param_t.Count; k++)
                    {
                        (double tLine, double tSpline, Vector2 point) hit = 
                            (line_intersection_param_t[k], spline_intersection_param_t[k], intersection_points[k]);

                        linespline_intersections[line.line_id].Add(hit);
                        splineline_intersections[spline.spline_id].Add(hit);
                    }

                }
            }


            // Create a new list to hold the split lines
            List<line_store> new_lines = new List<line_store>();

            foreach (var kvp in linespline_intersections)
            {
                int lineId = kvp.Key;
                List<(double tLine, double tSpline, Vector2 point)> line_intersection_data = kvp.Value;

                line_intersection_data.Sort((a, b) => a.tLine.CompareTo(b.tLine));

                // Dedupe near-duplicate tLine within PT_TOL-equivalent in t space.
                line_intersection_data = DedupeByKey(line_intersection_data, h => h.tParam1, tol: 1e-9);


                // Get the original line
                line_store originalLine = line_data.lineMap[lineId];

                Vector2 startPt = originalLine.lineStartPt;
                double currentT = 0.0;

                foreach (var (tLine, tSpline, pt) in line_intersection_data)
                {
                    // Create a new line segment from startPt to pt
                    line_store newLine = new line_store
                    {
                        line_id = 0,
                        lineStartPt = startPt,
                        lineEndPt = pt
                    };
                    new_lines.Add(newLine);

                    // Update startPt for the next segment
                    startPt = pt;
                    currentT = tLine;
                }

                // Add the last line segment from the last intersection point to the original line's end point
                line_store lastLine = new line_store
                {
                    line_id = 0,
                    lineStartPt = startPt,
                    lineEndPt = originalLine.lineEndPt
                };
                new_lines.Add(lastLine);
            }


            // Create a new list to hold the split splines
            List<spline_store> new_splines = new List<spline_store>();

            foreach(var kvp in splineline_intersections)
            {
                int splineId = kvp.Key;
                List<(double tLine, double tSpline, Vector2 point)> spline_intersection_data = kvp.Value;

                spline_intersection_data.Sort((a, b) => a.tSpline.CompareTo(b.tSpline));

                spline_intersection_data = DedupeByKey(spline_intersection_data, h => h.tParam2, tol: 1e-9);

                // Get the original spline
                spline_store originalSpline = spline_data.splineMap[splineId];

                int p = originalSpline.degree;
                int nCp = originalSpline.controlPoints.Count - 1;
                double uMin = originalSpline.knots[p];
                double uMax = originalSpline.knots[nCp + 1];
                double span = uMax - uMin;

                // Endpoints of the spline (true curve endpoints).
                Vector2 splineStartPt = originalSpline.GetSplinePoint(uMin);    // == PointAt(0)
                Vector2 splineEndPt = originalSpline.GetSplinePoint(uMax);      // == PointAt(1)

                // Create k+1 pieces: [uMin, u1], [u1, u2], ..., [uk, uMax]
                Vector2 prevPt = splineStartPt;
                double prevU = uMin;

                //   public void add_spline(int splineID, int degree, List<Vector2> controlPoints, List<double> weights,
                // List<double> knots, bool isClosed, bool isPeriodic, bool isRational, List< Vector2 > fitPoints)

                foreach (var (tLine, tSpline, pt) in spline_intersection_data)
                {
                    // Create a new spline segment from prevU to tSpline
                    //spline_store newspline = new spline_store
                    //{
                    //    spline_id = 0,
                    //    degree = originalSpline.degree,
                    //    controlPoints = new List<Vector2>(originalSpline.controlPoints),
                    //    weights = new List<double>(originalSpline.weights),
                    //    knots = new List<double>(originalSpline.knots),
                    //    isClosed =false,
                    //    isPeriodic = originalSpline.isPeriodic,
                    //    isRational = originalSpline.isRational,
                    //    fitPoints = null,
                    //};


// Exact knot insertion + de Casteljau split
// Convert the spline to Bézier form(per knot span), then split each Bézier at the local parameter.
// Then assemble the split pieces back into B-spline form, or keep them as Bézier pieces

                    // new_splines.Add(newspline);
                }

                // Last spline segment from last intersection to spline end
                //spline_store lastSpline = new spline_store
                //{
                //    spline_id = 0,
                //    degree = originalSpline.degree,
                //    controlPoints = new List<Vector2>(originalSpline.controlPoints),
                //    weights = new List<double>(originalSpline.weights),
                //    knots = new List<double>(originalSpline.knots),
                //    isClosed = false,
                //    isPeriodic = originalSpline.isPeriodic,
                //    isRational = originalSpline.isRational,
                //    fitPoints = null,
                //};

                //new_splines.Add(lastSpline);
            }


            // Clear the original lines and add the new split lines
            line_data.clear_lines();

            int LineId = 0;

            foreach (var newLine in new_lines)
            {
                line_data.add_line(LineId, newLine.lineStartPt, newLine.lineEndPt);
                LineId++;
            }

            //// Clear the original splines and add the new split splines
            //spline_data.clear_splines();

            //int SplineId = 0;

            //foreach (var newSpline in new_splines)
            //{
            //    spline_data.add_spline(SplineId, newSpline.degree, newSpline.controlPoints, newSpline.weights,
            //        newSpline.knots, newSpline.isClosed, newSpline.isPeriodic, newSpline.isRational, newSpline.fitPoints);
            //    SplineId++;
            //}


        }


        public static void Circle_Circle_Intersection_and_Splitting(ref circlelist_store circle_data)
        {
            // Perform circle-circle intersection and splitting
            // Circle - Circle Intersection and Splitting

            // Dictionary to store circle id and their corresponding intersecting param t values
            Dictionary<int, List<(double tSelf, double tOther, Vector2 point)>> circle_intersections = 
                new Dictionary<int, List<(double tSelf, double tOther, Vector2 point)>>();

            // Create a list of circles to process
            foreach (var circle in circle_data.circleMap.Values)
            {
                circle_intersections[circle.circle_id] = new List<(double tSelf, double tOther, Vector2 point)>();
            }

            for (int i = 0; i < circle_data.circleMap.Count; i++)
            {
                circle_store circle1 = circle_data.circleMap.ElementAt(i).Value;

                for (int j = i + 1; j < circle_data.circleMap.Count; j++)
                {
                    circle_store circle2 = circle_data.circleMap.ElementAt(j).Value;

                    Vector2 circle1_CenterPt = (circle1.circleCenterPt - geom_center) * model_scale;
                    Vector2 circle2_CenterPt = (circle2.circleCenterPt - geom_center) * model_scale;

                    float circle1_Radius = (float)(circle1.circleRadius * model_scale);
                    float circle2_Radius = (float)(circle2.circleRadius * model_scale);


                    GetCircleCircleIntersectionParameters(circle1_CenterPt, circle1_Radius, 
                                                (float)circle1.startAngle, (float)circle1.endAngle,
                                                 circle2_CenterPt, circle2_Radius, 
                                                 (float)circle2.startAngle, (float)circle2.endAngle,
                                                 out List<double> t1, out List<double> t2,
                                                 out List<Vector2> pts, PT_TOL);


                    for(int k = 0; k< t1.Count; k++)
                    {
                        (double t1, double t2, Vector2 point) hit_circle1 = 
                            (t1[k], t2[k], (pts[k] * (1.0f / model_scale)) + geom_center);

                        // For circle1, tSelf = t1[k]; for circle2, tSelf = t2[k].
                        if (Math.Abs(hit_circle1.t1 - circle1.startAngle) > PT_TOL && 
                            Math.Abs(hit_circle1.t1 - circle1.endAngle) > PT_TOL)
                        {
                            circle_intersections[circle1.circle_id].Add(hit_circle1);
                        }

                        (double t1, double t2, Vector2 point) hit_circle2 = 
                            (t2[k], t1[k], (pts[k] * (1.0f / model_scale)) + geom_center);

                        if (Math.Abs(hit_circle2.t1 - circle2.startAngle) > PT_TOL && 
                            Math.Abs(hit_circle2.t1 - circle2.endAngle) > PT_TOL)
                        {
                            circle_intersections[circle2.circle_id].Add(hit_circle2);
                        }
                    }

                }
            }



            // Split each circle at its hits.
            List<circle_store> new_circles = new List<circle_store>();

            foreach (var kvp in circle_intersections)
            {
                int circleId = kvp.Key;
                List<(double tSelf, double tOther, Vector2 point)> circle_intersection_data = kvp.Value;

                // Skip processing if there are no intersections for this circle
                if (circle_intersection_data.Count == 0) continue;

                circle_intersection_data.Sort((a, b) => a.tSelf.CompareTo(b.tSelf));

                // Dedupe near-duplicate tLine within PT_TOL-equivalent in t space.
                circle_intersection_data = DedupeByKey(circle_intersection_data, h => h.tParam1, tol: PT_TOL);

                // Get the original circle
                circle_store originalCircle = circle_data.circleMap[circleId];
                double StartAngle = originalCircle.startAngle;

                if (originalCircle.type == 0)
                {
                    // Full circle, split into segments based on intersection points
                    if (circle_intersection_data.Count == 1)
                    {
                        // Circle and circular arc intersection at one point, split into two circular arcs
                        var (tSelf, tOther, pt) = circle_intersection_data[0];

                        double endAngle1 = tSelf + Math.PI;
                        // Create the first circular arc segment from startAngle to tCircle
                        circle_store newCircle1 = new circle_store
                        {
                            circle_id = 0,
                            circleCenterPt = originalCircle.circleCenterPt,
                            circleRadius = originalCircle.circleRadius,
                            startAngle = tSelf,
                            endAngle = endAngle1,
                            type = 1
                        };
                        new_circles.Add(newCircle1);

                        circle_store newCircle2 = new circle_store
                        {
                            circle_id = 0,
                            circleCenterPt = originalCircle.circleCenterPt,
                            circleRadius = originalCircle.circleRadius,
                            startAngle = endAngle1,
                            endAngle = tSelf,
                            type = 1
                        };
                        new_circles.Add(newCircle2);

                    }
                    else
                    {
                        var (tSelf, tOther, pt) = circle_intersection_data[0];
                        StartAngle = tSelf;

                        for (int i = 1; i < circle_intersection_data.Count; i++)
                        {
                            var (tSelf2, tOther2, pt2) = circle_intersection_data[i];

                            // Create a new circular arc segment from startAngle to tSelf2
                            circle_store newCircle = new circle_store
                            {
                                circle_id = 0,
                                circleCenterPt = originalCircle.circleCenterPt,
                                circleRadius = originalCircle.circleRadius,
                                startAngle = StartAngle,
                                endAngle = tSelf2,
                                type = 1
                            };
                            new_circles.Add(newCircle);
                            // Update startAngle for the next segment
                            StartAngle = tSelf2;
                        }

                        // Last segment from last intersection point to first intersection point
                        circle_store lastCircle = new circle_store
                        {
                            circle_id = 0,
                            circleCenterPt = originalCircle.circleCenterPt,
                            circleRadius = originalCircle.circleRadius,
                            startAngle = StartAngle,
                            endAngle = tSelf,
                            type = 1
                        };
                        new_circles.Add(lastCircle);
                    }

                }
                else if (originalCircle.type == 1)
                {
                    // Circular arc, split into segments based on intersection points

                    foreach (var (tSelf, tOther, pt) in circle_intersection_data)
                    {
                        // Create a new circular arc segment from startAngle to EndAngle
                        circle_store newCircle = new circle_store
                        {
                            circle_id = 0,
                            circleCenterPt = originalCircle.circleCenterPt,
                            circleRadius = originalCircle.circleRadius,
                            startAngle = StartAngle,
                            endAngle = tSelf,
                            type = 1
                        };
                        new_circles.Add(newCircle);

                        // Update startAngle for the next segment
                        StartAngle = tSelf;
                    }

                    // Add the last circular arc segment from the last intersection point to the original circle's end angle
                    circle_store lastCircle = new circle_store
                    {
                        circle_id = 0,
                        circleCenterPt = originalCircle.circleCenterPt,
                        circleRadius = originalCircle.circleRadius,
                        startAngle = StartAngle,
                        endAngle = originalCircle.endAngle,
                        type = 1
                    };
                    new_circles.Add(lastCircle);

                }

            }

            // Remove the original circles that were split (one removal per circle).
            foreach (var kvp in circle_intersections)
            {
                if (kvp.Value.Count > 0)
                {
                    int circleId = kvp.Key;
                    circle_data.remove_circle(circleId);
                }
            }
                

            // Re-add pieces with fresh ids.
            HashSet<int> circle_id_list = new HashSet<int>(circle_data.circleMap.Keys);
            foreach (var newCircle in new_circles)
            {
                int newId = GetUniqueId(circle_id_list);
                circle_data.add_circle(newId, newCircle.circleCenterPt, 
                    newCircle.circleRadius, newCircle.startAngle, newCircle.endAngle, newCircle.type);
            }

        }


        public static void Circle_Ellipse_Intersection_and_Splitting(ref circlelist_store circle_data, ref ellipselist_store ellipse_data)
        {

            // Perform circle-ellipse intersection and splitting
            // Circle - Ellipse Intersection and Splitting

            // Dictionary to store Circle id, ellipse id and their corresponding intersecting param t values
            Dictionary<int, List<(double tCircle, double tEllipse, Vector2 point)>> circleellipse_intersections =
                new Dictionary<int, List<(double tCircle, double tEllipse, Vector2 point)>>();

            Dictionary<int, List<(double tCircle, double tEllipse, Vector2 point)>> ellipsecircle_intersections =
                new Dictionary<int, List<(double tCircle, double tEllipse, Vector2 point)>>();


            // Create a list of circles to process
            foreach (circle_store circle in circle_data.circleMap.Values)
            {
                circleellipse_intersections[circle.circle_id] = new List<(double tCircle, double tEllipse, Vector2 point)>();
            }
            // Create a list of ellipses to process
            foreach (ellipse_store ellipse in ellipse_data.ellipseMap.Values)
            {
                ellipsecircle_intersections[ellipse.ellipse_id] = new List<(double tCircle, double tEllipse, Vector2 point)>();
            }


            for (int i = 0; i < circle_data.circleMap.Count; i++)
            {
                circle_store circle = circle_data.circleMap.ElementAt(i).Value;

                for (int j = 0; j < ellipse_data.ellipseMap.Count; j++)
                {
                    ellipse_store ellipse = ellipse_data.ellipseMap.ElementAt(j).Value;

                    List<double> circle_intersection_param_t = new List<double>();
                    List<double> ellipse_intersection_param_t = new List<double>();
                    List<Vector2> intersection_points = new List<Vector2>();


                    Vector2 circle_CenterPt = (circle.circleCenterPt - geom_center) * model_scale;
                    float circle_Radius = (float)(circle.circleRadius * model_scale);

                    Vector2 ellipse_CenterPt = (ellipse.ellipseCenterPt - geom_center) * model_scale;
                    float ellipse_MajorAxis = (float)(ellipse.ellipseMajorAxis * model_scale);
                    float ellipse_MinorAxis = (float)(ellipse.ellipseMinorAxis * model_scale);


                    GetCircleEllipseIntersectionParameters(circle_CenterPt, circle_Radius,
                        (float)circle.startAngle, (float)circle.endAngle,
                        ellipse_CenterPt, ellipse_MajorAxis,
                        ellipse_MinorAxis, (float)ellipse.ellipseRotationAngle,
                        (float)ellipse.startParameter, (float)ellipse.endParameter,
                        out circle_intersection_param_t, out ellipse_intersection_param_t, out intersection_points, PT_TOL);


                    for (int k = 0; k < circle_intersection_param_t.Count; k++)
                    {
                        (double tCircle, double tEllipse, Vector2 point) hit =
                            (circle_intersection_param_t[k], ellipse_intersection_param_t[k], 
                            (intersection_points[k] * (1.0f / model_scale)) + geom_center);

                        if(Math.Abs(hit.tCircle - circle.startAngle) > PT_TOL && 
                            Math.Abs(hit.tCircle - circle.endAngle) > PT_TOL)
                        {
                            circleellipse_intersections[circle.circle_id].Add(hit);
                        }

                        if (Math.Abs(hit.tEllipse - ellipse.startParameter) > PT_TOL && 
                            Math.Abs(hit.tEllipse - ellipse.endParameter) > PT_TOL)
                        {
                            ellipsecircle_intersections[ellipse.ellipse_id].Add(hit);
                        }
                    }

                }
            }


            // Create a new list to hold the split circles
            List<circle_store> new_circles = new List<circle_store>();

            foreach (var kvp in circleellipse_intersections)
            {
                int circleId = kvp.Key;
                List<(double tCircle, double tEllipse, Vector2 point)> circle_intersection_data = kvp.Value;
                
                // Skip processing if there are no intersections for this circle    
                if (circle_intersection_data.Count == 0) continue;

                circle_intersection_data.Sort((a, b) => a.tCircle.CompareTo(b.tCircle));

                // Dedupe near-duplicate tCircle within PT_TOL-equivalent in t space.
                circle_intersection_data = DedupeByKey(circle_intersection_data, h => h.tParam1, tol: PT_TOL);

                // Get the original circle
                circle_store originalcircle = circle_data.circleMap[circleId];

                double StartAngle = originalcircle.startAngle;

                if (originalcircle.type == 0)
                {
                    // Full circle, split into segments based on intersection points
                    if (circle_intersection_data.Count == 1)
                    {
                        // Intersection at one point, split into two arcs
                        var (tCircle, tEllipse, pt) = circle_intersection_data[0];

                        double endAngle1 = tCircle + Math.PI;
                        // Create the first circular arc segment from startAngle to tCircle
                        circle_store newCircle1 = new circle_store
                        {
                            circle_id = 0,
                            circleCenterPt = originalcircle.circleCenterPt,
                            circleRadius = originalcircle.circleRadius,
                            startAngle = tCircle,
                            endAngle = endAngle1,
                            type = 1
                        };
                        new_circles.Add(newCircle1);

                        circle_store newCircle2 = new circle_store
                        {
                            circle_id = 0,
                            circleCenterPt = originalcircle.circleCenterPt,
                            circleRadius = originalcircle.circleRadius,
                            startAngle = endAngle1,
                            endAngle = tCircle,
                            type = 1
                        };
                        new_circles.Add(newCircle2);
                    }
                    else
                    {
                        var (tCircle1, tEllipse1, pt1) = circle_intersection_data[0];
                        StartAngle = tCircle1;

                        for (int i = 1; i < circle_intersection_data.Count; i++)
                        {
                            var (tCircle2, tEllipse2, pt2) = circle_intersection_data[i];

                            // Create a new circular arc segment from startAngle to tCircle
                            circle_store newCircle = new circle_store
                            {
                                circle_id = 0,
                                circleCenterPt = originalcircle.circleCenterPt,
                                circleRadius = originalcircle.circleRadius,
                                startAngle = StartAngle,
                                endAngle = tCircle2,
                                type = 1
                            };
                            new_circles.Add(newCircle);
                            // Update startAngle for the next segment
                            StartAngle = tCircle2;
                        }

                        // Last segment from last intersection point to first intersection point
                        circle_store lastCircle = new circle_store
                        {
                            circle_id = 0,
                            circleCenterPt = originalcircle.circleCenterPt,
                            circleRadius = originalcircle.circleRadius,
                            startAngle = StartAngle,
                            endAngle = tCircle1,
                            type = 1
                        };
                        new_circles.Add(lastCircle);
                    }


                }
                else if (originalcircle.type == 1)
                {
                    // Circular arc, split into segments based on intersection points

                    foreach (var (tCircle, tEllipse, pt) in circle_intersection_data)
                    {
                        // Create a new circular arc segment from startAngle to EndAngle
                        circle_store newCircle = new circle_store
                        {
                            circle_id = 0,
                            circleCenterPt = originalcircle.circleCenterPt,
                            circleRadius = originalcircle.circleRadius,
                            startAngle = StartAngle,
                            endAngle = tCircle,
                            type = 1
                        };
                        new_circles.Add(newCircle);

                        // Update startAngle for the next segment
                        StartAngle = tCircle;
                    }

                    // Add the last circular arc segment from the last intersection point to the original circle's end angle
                    circle_store lastCircle = new circle_store
                    {
                        circle_id = 0,
                        circleCenterPt = originalcircle.circleCenterPt,
                        circleRadius = originalcircle.circleRadius,
                        startAngle = StartAngle,
                        endAngle = originalcircle.endAngle,
                        type = 1
                    };
                    new_circles.Add(lastCircle);



                }

            }


            // Create a new list to hold the split ellipses
            List<ellipse_store> new_ellipses = new List<ellipse_store>();

            foreach (var kvp in ellipsecircle_intersections)
            {
                int ellipseId = kvp.Key;
                List<(double tCircle, double tEllipse, Vector2 point)> ellipse_intersection_data = kvp.Value;
                
                // Skip processing if there are no intersections for this ellipse    
                if (ellipse_intersection_data.Count == 0) continue;

                ellipse_intersection_data.Sort((a, b) => a.tEllipse.CompareTo(b.tEllipse));

                // Dedupe near-duplicate tCircle within PT_TOL-equivalent in t space.
                ellipse_intersection_data = DedupeByKey(ellipse_intersection_data, h => h.tParam2, tol: PT_TOL);

                // Get the original ellipse
                ellipse_store originalellipse = ellipse_data.ellipseMap[ellipseId];

                double StartAngle = originalellipse.startParameter;

                if (originalellipse.type == 0)
                {
                    // Full ellipse, split into segments based on intersection points
                    if (ellipse_intersection_data.Count == 1)
                    {
                        // Intersection at one point, split into two elliptical arcs
                        var (tCircle, tEllipse, pt) = ellipse_intersection_data[0];

                        double endAngle1 = tEllipse + Math.PI;
                        // Create the first elliptical arc segment from tEllipse to endAngle1
                        ellipse_store newEllipse1 = new ellipse_store
                        {
                            ellipse_id = 0,
                            ellipseCenterPt = originalellipse.ellipseCenterPt,
                            ellipseMajorAxis = originalellipse.ellipseMajorAxis,
                            ellipseMinorAxis = originalellipse.ellipseMinorAxis,
                            ellipseRotationAngle = originalellipse.ellipseRotationAngle,
                            startParameter = tEllipse,
                            endParameter = endAngle1,
                            type = 1
                        };
                        new_ellipses.Add(newEllipse1);

                        // Create the second elliptical arc segment from endAngle1 to tEllipse
                        ellipse_store newEllipse2 = new ellipse_store
                        {
                            ellipse_id = 0,
                            ellipseCenterPt = originalellipse.ellipseCenterPt,
                            ellipseMajorAxis = originalellipse.ellipseMajorAxis,
                            ellipseMinorAxis = originalellipse.ellipseMinorAxis,
                            ellipseRotationAngle = originalellipse.ellipseRotationAngle,
                            startParameter = endAngle1,
                            endParameter = tEllipse,
                            type = 1
                        };
                        new_ellipses.Add(newEllipse2);

                    }
                    else
                    {
                        var (tCircle1, tEllipse1, pt1) = ellipse_intersection_data[0];
                        StartAngle = tEllipse1;

                        for (int i = 1; i < ellipse_intersection_data.Count; i++)
                        {
                            var (tCircle2, tEllipse2, pt2) = ellipse_intersection_data[i];

                            // Create a new elliptical arc segment from startAngle to tEllipse2
                            ellipse_store newEllipse = new ellipse_store
                            {
                                ellipse_id = 0,
                                ellipseCenterPt = originalellipse.ellipseCenterPt,
                                ellipseMajorAxis = originalellipse.ellipseMajorAxis,
                                ellipseMinorAxis = originalellipse.ellipseMinorAxis,
                                ellipseRotationAngle = originalellipse.ellipseRotationAngle,
                                startParameter = StartAngle,
                                endParameter = tEllipse2,
                                type = 1
                            };
                            new_ellipses.Add(newEllipse);

                            // Update startAngle for the next segment
                            StartAngle = tEllipse2;
                        }

                        // Last segment from last intersection point to first intersection point
                        ellipse_store lastEllipse = new ellipse_store
                        {
                            ellipse_id = 0,
                            ellipseCenterPt = originalellipse.ellipseCenterPt,
                            ellipseMajorAxis = originalellipse.ellipseMajorAxis,
                            ellipseMinorAxis = originalellipse.ellipseMinorAxis,
                            ellipseRotationAngle = originalellipse.ellipseRotationAngle,
                            startParameter = StartAngle,
                            endParameter = tEllipse1,
                            type = 1
                        };
                        new_ellipses.Add(lastEllipse);
                    }

                }
                else if (originalellipse.type == 1)
                {
                    // Elliptical arc, split into segments based on intersection points

                    foreach (var (tCircle, tEllipse, pt) in ellipse_intersection_data)
                    {
                        // Create a new circular arc segment from startAngle to EndAngle
                        ellipse_store newEllipse = new ellipse_store
                        {
                            ellipse_id = 0,
                            ellipseCenterPt = originalellipse.ellipseCenterPt,
                            ellipseMajorAxis = originalellipse.ellipseMajorAxis,
                            ellipseMinorAxis = originalellipse.ellipseMinorAxis,
                            ellipseRotationAngle = originalellipse.ellipseRotationAngle,
                            startParameter = StartAngle,
                            endParameter = tEllipse,
                            type = 1
                        };
                        new_ellipses.Add(newEllipse);

                        // Update startAngle for the next segment
                        StartAngle = tEllipse;
                    }

                    // Add the last circular arc segment from the last intersection point to the original circle's end angle
                    ellipse_store lastEllipse = new ellipse_store
                    {
                        ellipse_id = 0,
                        ellipseCenterPt = originalellipse.ellipseCenterPt,
                        ellipseMajorAxis = originalellipse.ellipseMajorAxis,
                        ellipseMinorAxis = originalellipse.ellipseMinorAxis,
                        ellipseRotationAngle = originalellipse.ellipseRotationAngle,
                        startParameter = StartAngle,
                        endParameter = originalellipse.endParameter,
                        type = 1
                    };
                    new_ellipses.Add(lastEllipse);

                }
            }



            // Remove the original circles that have been split from the circle data
            foreach (var kvp in circleellipse_intersections)
            {
                if (kvp.Value.Count > 0)
                {
                    int circleID = kvp.Key;
                    circle_data.remove_circle(circleID);
                }
            }


            // Remove the original ellipses that have been split from the ellipse data
            foreach (var kvp in ellipsecircle_intersections)
            {
                if (kvp.Value.Count > 0)
                {
                    int ellipseId = kvp.Key;
                    ellipse_data.remove_ellipse(ellipseId);
                }
            }


            // Re-add pieces with fresh ids.
            HashSet<int> circle_id_list = new HashSet<int>(circle_data.circleMap.Keys);
            HashSet<int> ellipse_id_list = new HashSet<int>(ellipse_data.ellipseMap.Keys);

            // Add the new split circles
            foreach (var newCircle in new_circles)
            {
                int CircleId = GetUniqueId(circle_id_list);
                circle_data.add_circle(CircleId, newCircle.circleCenterPt, newCircle.circleRadius, 
                    newCircle.startAngle, newCircle.endAngle, newCircle.type);
            }

            // Add the new split ellipses
            foreach (var newEllipse in new_ellipses)
            {
                int EllipseId = GetUniqueId(ellipse_id_list);
                ellipse_data.add_ellipse(EllipseId, newEllipse.ellipseCenterPt, newEllipse.ellipseMajorAxis, newEllipse.ellipseMinorAxis,
                    newEllipse.ellipseRotationAngle, newEllipse.type, newEllipse.startParameter, newEllipse.endParameter);
            }

        }


        public static void Ellipse_Ellipse_Intersection_and_Splitting(ref ellipselist_store ellipse_data)
        {
            // Perform ellipse-ellipse intersection and splitting
            // Ellipse - Ellipse Intersection and Splitting

            // Dictionary to store ellipse id and their corresponding intersecting param t values
            Dictionary<int, List<(double tSelf, double tOther, Vector2 point)>> ellipse_intersections =
                new Dictionary<int, List<(double tSelf, double tOther, Vector2 point)>>();

            // Create a list of ellipses to process
            foreach (var ellipse in ellipse_data.ellipseMap.Values)
            {
                ellipse_intersections[ellipse.ellipse_id] = new List<(double tSelf, double tOther, Vector2 point)>();
            }

            for (int i = 0; i < ellipse_data.ellipseMap.Count; i++)
            {
                ellipse_store ellipse1 = ellipse_data.ellipseMap.ElementAt(i).Value;

                for (int j = i + 1; j < ellipse_data.ellipseMap.Count; j++)
                {
                    ellipse_store ellipse2 = ellipse_data.ellipseMap.ElementAt(j).Value;

                    Vector2 ellipse1_CenterPt = (ellipse1.ellipseCenterPt - geom_center) * model_scale;
                    float ellipse1_MajorAxis = (float)(ellipse1.ellipseMajorAxis * model_scale);
                    float ellipse1_MinorAxis = (float)(ellipse1.ellipseMinorAxis * model_scale);

                    Vector2 ellipse2_CenterPt = (ellipse2.ellipseCenterPt - geom_center) * model_scale;
                    float ellipse2_MajorAxis = (float)(ellipse2.ellipseMajorAxis * model_scale);
                    float ellipse2_MinorAxis = (float)(ellipse2.ellipseMinorAxis * model_scale);



                    GetEllipseEllipseIntersectionParameters(ellipse1_CenterPt, ellipse1_MajorAxis,
                                                ellipse1_MinorAxis, (float)ellipse1.ellipseRotationAngle,
                                                (float)ellipse1.startParameter, (float)ellipse1.endParameter,
                                                 ellipse2_CenterPt, ellipse2_MajorAxis,
                                                 ellipse2_MinorAxis, (float)ellipse2.ellipseRotationAngle,
                                                 (float)ellipse2.startParameter, (float)ellipse2.endParameter,
                                                 out List<double> t1, out List<double> t2,
                                                 out List<Vector2> pts, PT_TOL);


                    for (int k = 0; k < t1.Count; k++)
                    {

                        (double t1, double t2, Vector2 point) hit = 
                            (t1[k], t2[k], (pts[k] * (1.0f/ model_scale)) + geom_center);

                        // For ellipse1, tSelf = t1[k]; for ellipse2, tSelf = t2[k].
                        if (Math.Abs(hit.t1 - ellipse1.startParameter) > PT_TOL && 
                            Math.Abs(hit.t1 - ellipse1.endParameter) > PT_TOL)
                        {
                            ellipse_intersections[ellipse1.ellipse_id].Add((t1[k], t2[k], pts[k]));
                        }

                        if (Math.Abs(hit.t2 - ellipse2.startParameter) > PT_TOL && 
                            Math.Abs(hit.t2 - ellipse2.endParameter) > PT_TOL)
                        {
                            ellipse_intersections[ellipse2.ellipse_id].Add((t2[k], t1[k], pts[k]));
                        }
                    }

                }
            }



            // Split each ellipse at its hits.
            List<ellipse_store> new_ellipses = new List<ellipse_store>();

            foreach (var kvp in ellipse_intersections)
            {
                int ellipseId = kvp.Key;
                List<(double tSelf, double tOther, Vector2 point)> ellipse_intersection_data = kvp.Value;

                // Skip processing if there are no intersections for this ellipse    
                if (ellipse_intersection_data.Count == 0) continue;


                ellipse_intersection_data.Sort((a, b) => a.tSelf.CompareTo(b.tSelf));

                // Dedupe near-duplicate tLine within PT_TOL-equivalent in t space.
                ellipse_intersection_data = DedupeByKey(ellipse_intersection_data, h => h.tParam1, tol: PT_TOL);

                // Get the original ellipse
                ellipse_store originalEllipse = ellipse_data.ellipseMap[ellipseId];
                double StartAngle = originalEllipse.startParameter;


                if (originalEllipse.type == 0)
                {
                    // Full ellipse, split into segments based on intersection points
                    if (ellipse_intersection_data.Count == 1)
                    {
                        // Intersection at one point, split into two elliptical arcs
                        var (tSelf, tOther, pt) = ellipse_intersection_data[0];

                        double endAngle1 = tSelf + Math.PI;
                        // Create the first elliptical arc segment from tSelf to endAngle1
                        ellipse_store newEllipse1 = new ellipse_store
                        {
                            ellipse_id = 0,
                            ellipseCenterPt = originalEllipse.ellipseCenterPt,
                            ellipseMajorAxis = originalEllipse.ellipseMajorAxis,
                            ellipseMinorAxis = originalEllipse.ellipseMinorAxis,
                            ellipseRotationAngle = originalEllipse.ellipseRotationAngle,
                            startParameter = tSelf,
                            endParameter = endAngle1,
                            type = 1
                        };
                        new_ellipses.Add(newEllipse1);

                        // Create the second elliptical arc segment from endAngle1 to tSelf
                        ellipse_store newEllipse2 = new ellipse_store
                        {
                            ellipse_id = 0,
                            ellipseCenterPt = originalEllipse.ellipseCenterPt,
                            ellipseMajorAxis = originalEllipse.ellipseMajorAxis,
                            ellipseMinorAxis = originalEllipse.ellipseMinorAxis,
                            ellipseRotationAngle = originalEllipse.ellipseRotationAngle,
                            startParameter = endAngle1,
                            endParameter = tSelf,
                            type = 1
                        };
                        new_ellipses.Add(newEllipse2);

                    }
                    else
                    {
                        var (tSelf1, tOther1, pt1) = ellipse_intersection_data[0];
                        StartAngle = tSelf1;

                        for (int i = 1; i < ellipse_intersection_data.Count; i++)
                        {
                            var (tSelf2, tOther2, pt2) = ellipse_intersection_data[i];

                            // Create a new elliptical arc segment from startAngle to tEllipse2
                            ellipse_store newEllipse = new ellipse_store
                            {
                                ellipse_id = 0,
                                ellipseCenterPt = originalEllipse.ellipseCenterPt,
                                ellipseMajorAxis = originalEllipse.ellipseMajorAxis,
                                ellipseMinorAxis = originalEllipse.ellipseMinorAxis,
                                ellipseRotationAngle = originalEllipse.ellipseRotationAngle,
                                startParameter = StartAngle,
                                endParameter = tSelf2,
                                type = 1
                            };
                            new_ellipses.Add(newEllipse);

                            // Update startAngle for the next segment
                            StartAngle = tSelf2;
                        }

                        // Last segment from last intersection point to first intersection point
                        ellipse_store lastEllipse = new ellipse_store
                        {
                            ellipse_id = 0,
                            ellipseCenterPt = originalEllipse.ellipseCenterPt,
                            ellipseMajorAxis = originalEllipse.ellipseMajorAxis,
                            ellipseMinorAxis = originalEllipse.ellipseMinorAxis,
                            ellipseRotationAngle = originalEllipse.ellipseRotationAngle,
                            startParameter = StartAngle,
                            endParameter = tSelf1,
                            type = 1
                        };
                        new_ellipses.Add(lastEllipse);
                    }

                }
                else if (originalEllipse.type == 1)
                {
                    // Elliptical arc, split into segments based on intersection points

                    foreach (var (tSelf, tOther, pt) in ellipse_intersection_data)
                    {
                        // Create a new circular arc segment from startAngle to EndAngle
                        ellipse_store newEllipse = new ellipse_store
                        {
                            ellipse_id = 0,
                            ellipseCenterPt = originalEllipse.ellipseCenterPt,
                            ellipseMajorAxis = originalEllipse.ellipseMajorAxis,
                            ellipseMinorAxis = originalEllipse.ellipseMinorAxis,
                            ellipseRotationAngle = originalEllipse.ellipseRotationAngle,
                            startParameter = StartAngle,
                            endParameter = tSelf,
                            type = 1
                        };
                        new_ellipses.Add(newEllipse);

                        // Update startAngle for the next segment
                        StartAngle = tSelf;
                    }

                    // Add the last circular arc segment from the last intersection point to the original circle's end angle
                    ellipse_store lastEllipse = new ellipse_store
                    {
                        ellipse_id = 0,
                        ellipseCenterPt = originalEllipse.ellipseCenterPt,
                        ellipseMajorAxis = originalEllipse.ellipseMajorAxis,
                        ellipseMinorAxis = originalEllipse.ellipseMinorAxis,
                        ellipseRotationAngle = originalEllipse.ellipseRotationAngle,
                        startParameter = StartAngle,
                        endParameter = originalEllipse.endParameter,
                        type = 1
                    };
                    new_ellipses.Add(lastEllipse);

                }

            }

            // Remove the original ellipses that were split (one removal per ellipse).
            foreach (var kvp in ellipse_intersections)
            {
                if (kvp.Value.Count > 0)
                {
                    int ellipseId = kvp.Key;
                    ellipse_data.remove_ellipse(ellipseId);
                }
            }
                

            // Re-add pieces with fresh ids.
            HashSet<int> ellipse_id_list = new HashSet<int>(ellipse_data.ellipseMap.Keys);

            foreach (var newEllipse in new_ellipses)
            {
                int newId = GetUniqueId(ellipse_id_list);
                ellipse_data.add_ellipse(newId, newEllipse.ellipseCenterPt,
                    newEllipse.ellipseMajorAxis, newEllipse.ellipseMinorAxis,
                    newEllipse.ellipseRotationAngle,
                    newEllipse.type,
                    newEllipse.startParameter, newEllipse.endParameter);
            }

        }



        /// <summary>
        /// Returns the smallest non-negative integer not currently in <paramref name="idList"/>,
        /// and records it in the set so subsequent calls return different ids.
        /// </summary>
        private static int GetUniqueId(HashSet<int> idList)
        {
            int candidate = 0;
            while (idList.Contains(candidate))
                candidate++;
            idList.Add(candidate);
            return candidate;
        }




        #region "Line - Line Helper Functions"

          /// <summary>
        /// Computes the transversal intersection point and parameters of two segments.
        /// </summary>
        public static void GetLineLineIntersectionParameters(
            Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4, 
            out List<double> t1, out List<double> t2, out List<Vector2> point,
            double eps = 1e-6)
        {

            t1 = new List<double>();
            t2 = new List<double>();
            point = new List<Vector2>();

            double d1x = p2.X - p1.X, d1y = p2.Y - p1.Y;
            double d2x = p4.X - p3.X, d2y = p4.Y - p3.Y;

            double len1 = Math.Sqrt(d1x * d1x + d1y * d1y);
            double len2 = Math.Sqrt(d2x * d2x + d2y * d2y);
            if (len1 < 1e-15 || len2 < 1e-15) return;   // degenerate segment

            double cross = d1x * d2y - d1y * d2x;       // = cross(d1, d2)
            double scale = len1 * len2;
            if (Math.Abs(cross) < eps * scale) return;  // parallel

            double rx = p3.X - p1.X, ry = p3.Y - p1.Y;

            // Correct formulas:
            //   t1 = cross(r, d2) / cross(d1, d2)
            //   t2 = cross(r, d1) / cross(d1, d2)
            double t_1 = (rx * d2y - ry * d2x) / cross;
            double t_2 = (rx * d1y - ry * d1x) / cross;

            // Range check (with tolerance), then snap to endpoints.
            if (t_1 < -eps || t_1 > 1 + eps) return;
            if (t_2 < -eps || t_2 > 1 + eps) return;
            if (t_1 < 0) t_1 = 0; else if (t_1 > 1) t_1 = 1;
            if (t_2 < 0) t_2 = 0; else if (t_2 > 1) t_2 = 1;

            t1.Add(t_1);
            t2.Add(t_2);
            point.Add(new Vector2(
                (float)(p1.X + t_1 * d1x),
                (float)(p1.Y + t_1 * d1y)));

        }



        #endregion


        #region "Line - Circle Helper Functions"

        // Solves |start + t*d - center|^2 = r^2 for t in [0,1].
        // Returns the roots (0, 1, or 2) in ascending order.
        // Collapses a tangent to a single root. Returns 0 for a miss or degenerate segment.
        private static int SolveLineCircle(Vector2 start, Vector2 end, Vector2 center, float radius,
            out double t0, out double t1, double eps = 1e-6)
        {
            t0 = t1 = 0.0;

            double dx = end.X - start.X, dy = end.Y - start.Y;
            double fx = start.X - center.X, fy = start.Y - center.Y;

            double a = dx * dx + dy * dy;
            if (a < eps * eps) return 0;                       // zero-length segment

            double b = 2.0 * (fx * dx + fy * dy);
            double c = fx * fx + fy * fy - (double)radius * radius;

            double disc = b * b - 4.0 * a * c;
            if (disc < -eps) return 0;                       // infinite line misses circle
            if (disc < 0) disc = 0;                          // snap near-tangent

            double sqrtDisc = Math.Sqrt(disc);
            double inv2a = 1.0 / (2.0 * a);
            double r0 = (-b - sqrtDisc) * inv2a;
            double r1 = (-b + sqrtDisc) * inv2a;
            if (r0 > r1) { double tmp = r0; r0 = r1; r1 = tmp; }

            // Keep roots that lie on the segment (with eps slack), snap to endpoints.
            int n = 0;
            double[] roots = { r0, r1 };
            for (int i = 0; i < 2; i++)
            {
                double t = roots[i];
                if (t < -eps || t > 1.0 + eps) continue;
                if (t < eps) t = 0.0;
                else if (t > 1.0 - eps) t = 1.0;

                if (n == 0) t0 = t;
                else if (Math.Abs(t - t0) > eps) t1 = t;     // collapse double root
                if (n > 0 && Math.Abs(t - t0) <= eps) continue;
                n++;
            }
            return n;
        }




        //private static double Normalize(double angle)
        //{
        //    double twoPi = 2.0 * Math.PI;
        //    return ((angle % twoPi) + twoPi) % twoPi;
        //}

        //// CCW sweep from `from` to `to`, in (0, 2π].
        //// Returns 0.0 if from == to (mod 2π), which the caller treats as degenerate.
        //private static double CCWSweep(double from, double to)
        //{
        //    double twoPi = 2.0 * Math.PI;
        //    double d = Normalize(to) - Normalize(from);
        //    if (d < 0) d += twoPi;
        //    return d;
        //}

        //private static double PointAngle(Vector2 p, Vector2 center)
        //{
        //    return Normalize(Math.Atan2(p.Y - center.Y, p.X - center.X));
        //}


        public static void GetLineCircleIntersectionParameters(Vector2 start, Vector2 end, 
            Vector2 center, float radius, float startAngle, float endAngle,
            out List<double> line_intersection_param_t,
            out List<double> circle_intersection_param_t,
            out List<Vector2> intersection_points,
            double eps = 1e-6)
        {

            // Local lists — these are what TryHit appends to.
            var tLineList = new List<double>();
            var tCircleList = new List<double>();
            var pointsList = new List<Vector2>();

            int n = SolveLineCircle(start, end, center, radius, out double t0, out double t1, eps);
            if (n == 0)
            {
                // Must still assign the out parameters.
                line_intersection_param_t = tLineList;
                circle_intersection_param_t = tCircleList;
                intersection_points = pointsList;
                return;
            }

            Vector2 d = end - start;
            const double TWO_PI = 2.0 * Math.PI;
            double ANG_EPS = eps;   // angular tolerance, radians

            double rawSweep = (double)endAngle - (double)startAngle;

            double sweep;
            if (Math.Abs(rawSweep) >= TWO_PI - ANG_EPS)
            {
                // One full turn (or more) — a closed loop.
                sweep = TWO_PI;
            }
            else
            {
                sweep = rawSweep % TWO_PI; // (-2π, 2π)
                if (sweep <= 0.0) sweep += TWO_PI;// (0, 2π]
            }

          

            void TryHit(double t)
            {
                if (t < -1e-12 || t > 1.0 + 1e-12) return;
                if (t < 0.0) t = 0.0;
                if (t > 1.0) t = 1.0;

                Vector2 P_line = new Vector2(
                    (float)(start.X + t * d.X),
                    (float)(start.Y + t * d.Y));

                double theta = Math.Atan2(P_line.Y - center.Y, P_line.X - center.X);

                // Relative angle from start, wrapped CCW into [0, 2π).
                double rel = theta - (double)startAngle;
                rel -= TWO_PI * Math.Floor(rel / TWO_PI);

                // Outside the arc's CCW extent?
                if (rel > sweep + ANG_EPS) return;

                double thetaUnrolled = (double)startAngle + rel;

                if (thetaUnrolled < (double)startAngle - ANG_EPS) return;
                if (thetaUnrolled > (double)startAngle + sweep + ANG_EPS) return;

                thetaUnrolled -= TWO_PI * Math.Floor(thetaUnrolled / TWO_PI);  // now in [0, 2π)

                if(thetaUnrolled == 0.0) thetaUnrolled += TWO_PI;

                Vector2 P_circle = new Vector2(
                    (float)(center.X + radius * Math.Cos(thetaUnrolled)),
                    (float)(center.Y + radius * Math.Sin(thetaUnrolled)));

                Vector2 P_shared = new Vector2(
                    0.5f * (P_line.X + P_circle.X),
                    0.5f * (P_line.Y + P_circle.Y));

                tLineList.Add(t);
                tCircleList.Add(thetaUnrolled);
                pointsList.Add(P_shared);
            }

            TryHit(t0);
            if (n == 2) TryHit(t1);

            // Assign back to the out parameters.
            line_intersection_param_t = tLineList;
            circle_intersection_param_t = tCircleList;
            intersection_points = pointsList;

        }


        // Normalize an angle to [0, 2π).
        private static double NormalizeCCW(double a)
        {
            double twoPi = 2.0 * Math.PI;
            double r = a % twoPi;
            if (r < 0) r += twoPi;
            return r;
        }


        private static List<(double tParam1, double tParam2, Vector2 point)> DedupeByKey(List<(double tParam1, double tParam2,
            Vector2 point)> items, Func<(double tParam1, double tParam2, Vector2 point), double> keySelector,
    double tol = 1e-6)
        {
            items.Sort((a, b) => keySelector(a).CompareTo(keySelector(b)));
            var result = new List<(double tParam1, double tParam2, Vector2 point)>();
            foreach (var it in items)
            {
                if (result.Count > 0 && Math.Abs(keySelector(it) - keySelector(result[result.Count - 1])) <= tol)
                    continue;
                result.Add(it);
            }
            return result;
        }



        #endregion


        #region "Line - Ellipse Helper Functions"

        // Solves for t in [0,1] where segment (start + t*d) crosses the ellipse
        // centered at `center`, rotated by `ellipseRotationAngle` (radians, CCW from +X),
        // with semi-axes MajorAxis (a) and MinorAxis (b).
        // Returns 0, 1, or 2 roots in ascending order. Tangent collapses to one root.
        private static int SolveLineEllipse(
            Vector2 start, Vector2 end, Vector2 center,
            float MajorAxis, float MinorAxis, float ellipseRotationAngle_rad,
            out double t0, out double t1, double eps = 1e-6)
        {
            t0 = t1 = 0.0;

            double a = MajorAxis;                 // semi-major
            double b = MinorAxis;                 // semi-minor
            if (a < eps || b < eps) return 0;     // degenerate ellipse

            double cosT = Math.Cos(ellipseRotationAngle_rad);
            double sinT = Math.Sin(ellipseRotationAngle_rad);

            // Local frame axes: u = major-axis direction, v = minor-axis direction
            double ux = cosT, uy = sinT;
            double vx = -sinT, vy = cosT;

            // Segment direction and start offset from center, in world
            double dx = end.X - start.X, dy = end.Y - start.Y;
            double fx = start.X - center.X, fy = start.Y - center.Y;

            // Project into the ellipse's local frame
            double du = dx * ux + dy * uy;
            double dv = dx * vx + dy * vy;
            double fu = fx * ux + fy * uy;
            double fv = fx * vx + fy * vy;

            double a2 = a * a, b2 = b * b;

            // Quadratic A t^2 + B t + C = 0 from
            // (fu + t du)^2 / a^2 + (fv + t dv)^2 / b^2 = 1
            double A = b2 * du * du + a2 * dv * dv;
            if (A < eps * eps) return 0;          // zero-length segment

            double B = 2.0 * (b2 * fu * du + a2 * fv * dv);
            double C = b2 * fu * fu + a2 * fv * fv - a2 * b2;

            double disc = B * B - 4.0 * A * C;
            if (disc < -eps) return 0;            // infinite line misses the ellipse
            if (disc < 0) disc = 0;               // snap near-tangent

            double sqrtDisc = Math.Sqrt(disc);
            double inv2A = 1.0 / (2.0 * A);
            double r0 = (-B - sqrtDisc) * inv2A;
            double r1 = (-B + sqrtDisc) * inv2A;
            if (r0 > r1) { double tmp = r0; r0 = r1; r1 = tmp; }

            int n = 0;
            double[] roots = { r0, r1 };
            for (int i = 0; i < 2; i++)
            {
                double t = roots[i];
                if (t < -eps || t > 1.0 + eps) continue;
                if (t < eps) t = 0.0;
                else if (t > 1.0 - eps) t = 1.0;

                if (n == 0) t0 = t;
                else if (Math.Abs(t - t0) > eps) t1 = t;
                if (n > 0 && Math.Abs(t - t0) <= eps) continue;
                n++;
            }
            return n;
        }



        public static void GetLineEllipseIntersectionParameters(Vector2 start, Vector2 end,
            Vector2 center, float MajorAxis, float MinorAxis, float ellipseRotationAngle,
            float startAngle, float endAngle,
            out List<double> line_intersection_param_t,
            out List<double> ellipse_intersection_param_t,
            out List<Vector2> intersection_points,
            double eps = 1e-6)
        {

            // Local lists — these are what TryHit appends to.
            var tLineList = new List<double>();
            var tEllipseList = new List<double>();
            var pointsList = new List<Vector2>();


            int n = SolveLineEllipse(start, end, center, MajorAxis, MinorAxis, 
                ellipseRotationAngle, out double t0, out double t1, eps);

            if (n == 0)
            {
                // Must still assign the out parameters.
                line_intersection_param_t = tLineList;
                ellipse_intersection_param_t = tEllipseList;
                intersection_points = pointsList;
                return;
            }

            Vector2 d = end - start;
            const double TWO_PI = 2.0 * Math.PI;
            double ANG_EPS = eps;   // angular tolerance, radians

            double rawSweep = (double)endAngle - (double)startAngle;

            double sweep;
            if (Math.Abs(rawSweep) >= TWO_PI - ANG_EPS)
            {
                // One full turn (or more) — a closed loop.
                sweep = TWO_PI;
            }
            else
            {     
                // Sweep in [0, 2π]. Handles wrap-around arcs and full ellipses.
                sweep = rawSweep % TWO_PI; // (-2π, 2π)
                if (sweep <= 0.0) sweep += TWO_PI;// (0, 2π]
            }


            double cosR = Math.Cos(ellipseRotationAngle);
            double sinR = Math.Sin(ellipseRotationAngle);
         
            void TryHit(double t)
            {
                if (t < -1e-12 || t > 1.0 + 1e-12) return;
                if (t < 0.0) t = 0.0;
                if (t > 1.0) t = 1.0;

                Vector2 P_line = new Vector2(
                    (float)(start.X + t * d.X),
                    (float)(start.Y + t * d.Y));

                // Transform P_line into the ellipse's local frame.
                double dxW = P_line.X - center.X;
                double dyW = P_line.Y - center.Y;
                double uLocal = dxW * cosR + dyW * sinR;
                double vLocal = -dxW * sinR + dyW * cosR;

                // Eccentric anomaly (native ellipse parameter).
                double theta = Math.Atan2(vLocal / MinorAxis, uLocal / MajorAxis);

                // Relative angle from start, wrapped CCW into [0, 2π).
                double rel = theta - (double)startAngle;
                rel -= TWO_PI * Math.Floor(rel / TWO_PI);

                // Outside the arc's CCW extent?
                if (rel > sweep + ANG_EPS) return;

                double thetaUnrolled = (double)startAngle + rel;
              
                if (thetaUnrolled < (double)startAngle - ANG_EPS) return;
                if (thetaUnrolled > (double)startAngle + sweep + ANG_EPS) return;

                thetaUnrolled -= TWO_PI * Math.Floor(thetaUnrolled / TWO_PI);  // now in [0, 2π)

                if (thetaUnrolled == 0.0) thetaUnrolled += TWO_PI;

                // For the shared point, use P_line directly. P_line is on the ellipse
                // (up to double-precision rounding), and the ellipse's PointAt would
                // evaluate to the same point. Using P_line avoids float roundoff noise.
                Vector2 P_shared = P_line;

                tLineList.Add(t);
                tEllipseList.Add(thetaUnrolled);
                pointsList.Add(P_shared);
            }

            TryHit(t0);
            if (n == 2) TryHit(t1);

            line_intersection_param_t = tLineList;
            ellipse_intersection_param_t = tEllipseList;
            intersection_points = pointsList;

        }

        #endregion


        #region "Circle - Circle Helper Functions"


        /// <summary>
        /// Solves the intersection of two circles.
        /// Returns false if they do not intersect (separate, or one inside the other,
        /// or concentric with different radii). Returns true with one point for a
        /// tangency (external or internal), two points for a proper crossing.
        /// Does NOT handle the coincident case (d == 0, r1 == r2) — caller must check.
        /// </summary>
        private static bool TryIntersectTwoCircles(
            Vector2 c1, double r1, Vector2 c2, double r2,
            out Vector2 p0, out Vector2 p1, out bool hasSecond,
            double eps = 1e-6)
        {
            p0 = p1 = default;
            hasSecond = false;

            double dx = c2.X - c1.X, dy = c2.Y - c1.Y;
            double dSq = dx * dx + dy * dy;
            double d = Math.Sqrt(dSq);

            // Concentric: no intersection unless coincident (caller handles coincident).
            if (d < eps)
                return false;

            // No intersection if separate or one inside the other.
            if (d > r1 + r2 + eps) return false;
            if (d < Math.Abs(r1 - r2) - eps) return false;

            // Distance from c1 to the radical line along the c1->c2 axis.
            double a = (r1 * r1 - r2 * r2 + dSq) / (2.0 * d);

            // Half-chord length. Clamp to 0 to absorb rounding at tangency.
            double hSq = r1 * r1 - a * a;
            if (hSq < 0) hSq = 0;
            double h = Math.Sqrt(hSq);

            // Midpoint on the radical line.
            double mx = c1.X + a * dx / d;
            double my = c1.Y + a * dy / d;

            // Perpendicular unit direction.
            double px = -dy / d, py = dx / d;

            p0 = new Vector2((float)(mx + h * px), (float)(my + h * py));

            if (h > eps)
            {
                p1 = new Vector2((float)(mx - h * px), (float)(my - h * py));
                hasSecond = true;
            }
            return true;
        }


        private static double PointAngle(Vector2 start, Vector2 d, double t, Vector2 center)
        {
            double px = start.X + t * d.X;
            double py = start.Y + t * d.Y;
            double ang = Math.Atan2(py - center.Y, px - center.X);
            return ang < 0 ? ang + 2.0 * Math.PI : ang;
        }



        // Arc convention: CCW sweep from startAngle to endAngle, radians, [0, 2π).
        private static bool AngleInArc(double angle, double startAngle, double endAngle)
        {
            const double TWO_PI = 2.0 * Math.PI;
            const double ANG_EPS = 1e-6;   // angular tolerance, radians

            angle = ((angle % TWO_PI) + TWO_PI) % TWO_PI;
            startAngle = ((startAngle % TWO_PI) + TWO_PI) % TWO_PI;
            endAngle = ((endAngle % TWO_PI) + TWO_PI) % TWO_PI;


            double rawsweep = (double)endAngle - (double)startAngle;
            double sweep;
            if (Math.Abs(rawsweep) >= TWO_PI - ANG_EPS)
            {
                // One full turn (or more) — a closed loop.
                sweep = TWO_PI;
            }
            else
            {
                sweep = rawsweep % TWO_PI; // (-2π, 2π)
                if (sweep <= 0.0) sweep += TWO_PI;// (0, 2π]
            }


            //double sweep = endAngle - startAngle;
            //if (sweep < 0) sweep += twoPi;
            //if (sweep < eps) return false;              // zero-sweep arc (use circle routine)

            double rel = angle - startAngle;
            if (rel < 0) rel += TWO_PI;
            return rel <= sweep + ANG_EPS;
        }



        private static void GetCircleCircleIntersectionParameters( Vector2 center1, float radius1,
            float startAngle1, float endAngle1,
            Vector2 center2, float radius2,
            float startAngle2, float endAngle2,
            out List<double> t1, out List<double> t2,
            out List<Vector2> pts,
            double eps = 1e-6)
        {

            // const double PT_TOL = 1e-6;   // tolerance for deduping near-duplicate points

            // Local lists — these are what TryHit appends to.
            var tCircle1 = new List<double>();
            var tCircle2 = new List<double>();
            var pointsList = new List<Vector2>();

            // ---- Coincident-circle guard ----
            double dcx = center2.X - center1.X, dcy = center2.Y - center1.Y;
            double dc = Math.Sqrt(dcx * dcx + dcy * dcy);

            if (dc < eps && Math.Abs(radius1 - radius2) < eps)
            {
                // Coincident circles are unsupported; deduplicate upstream.
                t1 = tCircle1;
                t2 = tCircle2;
                pts = pointsList;
                return;
            }

            if (!TryIntersectTwoCircles(center1, radius1, center2, radius2,
                                        out Vector2 p0, out Vector2 p1,
                                        out bool hasSecond, eps))
            {
                t1 = tCircle1;
                t2 = tCircle2;
                pts = pointsList;
                return;
            }

            const double TWO_PI = 2.0 * Math.PI;
            double ANG_EPS = eps;   // angular tolerance, radians

            // Arc sweeps (CCW, in [0, 2π]).
            double rawsweep1 = (double)endAngle1 - (double)startAngle1;
            double sweep1;
            if (Math.Abs(rawsweep1) >= TWO_PI - ANG_EPS)
            {
                // One full turn (or more) — a closed loop.
                sweep1 = TWO_PI;
            }
            else
            {
                sweep1 = rawsweep1 % TWO_PI; // (-2π, 2π)
                if (sweep1 <= 0.0) sweep1 += TWO_PI;// (0, 2π]
            }


            double rawsweep2 = (double)endAngle2 - (double)startAngle2;
            double sweep2;
            if (Math.Abs(rawsweep2) >= TWO_PI - ANG_EPS)
            {
                // One full turn (or more) — a closed loop.
                sweep2 = TWO_PI;
            }
            else
            {
                sweep2 = rawsweep2 % TWO_PI; // (-2π, 2π)
                if (sweep2 <= 0.0) sweep2 += TWO_PI;// (0, 2π]
            }



            void TryHit(Vector2 p)
            {
                double absAngle1 = PointAngle(p, Vector2.Zero, 0.0,  center1);
                double absAngle2 = PointAngle(p, Vector2.Zero, 0.0,  center2);

                // Filter: must be within both arcs (AngleInArc handles wrap-around).
                if (!AngleInArc(absAngle1, startAngle1, startAngle1 + sweep1)) return;
                if (!AngleInArc(absAngle2, startAngle2, startAngle2 + sweep2)) return;

                // Native (unrolled) parameter for each circle.
                double native1 = startAngle1 + NormalizeCCW(absAngle1 - startAngle1);
                double native2 = startAngle2 + NormalizeCCW(absAngle2 - startAngle2);

                tCircle1.Add(native1);
                tCircle2.Add(native2);
                pointsList.Add(p);   // p is already the shared point
            }

            TryHit(p0);
            if (hasSecond) TryHit(p1);

            t1 = tCircle1;
            t2 = tCircle2;
            pts = pointsList;

        }

        #endregion


        #region "Circle - Ellipse Helper Functions"

        /// <summary>
        /// Finds circle-ellipse intersections by sampling g(θ) on the circle and
        /// refining sign changes. Returns θ values on the circle, sorted ascending.
        /// Tangencies are included as roots (single θ, not a sign change).
        /// </summary>
        private static List<double> SolveCircleEllipse(
            Vector2 circleCenter, double circleRadius,
            Vector2 ellipseCenter, double a, double b, double rotation,
            double eps = 1e-6)
        {
            var hits = new List<double>();
            if (circleRadius < eps || a < eps || b < eps) return hits;

            double cosT = Math.Cos(rotation), sinT = Math.Sin(rotation);
            double ux = cosT, uy = sinT;
            double vx = -sinT, vy = cosT;

            double a2 = a * a, b2 = b * b;

            // F(P) for a point P, in the ellipse's local frame.
            double F(double px, double py)
            {
                double ex = px - ellipseCenter.X, ey = py - ellipseCenter.Y;
                double lu = ex * ux + ey * uy;
                double lv = ex * vx + ey * vy;
                return ((lu * lu) / a2) + ((lv * lv) / b2) - 1.0;
            }

            // g(θ) = F(circle point at θ)
            double G(double theta)
            {
                double px = circleCenter.X + circleRadius * Math.Cos(theta);
                double py = circleCenter.Y + circleRadius * Math.Sin(theta);
                return F(px, py);
            }

            const int N = 512;
            double step = 2.0 * Math.PI / N;
            double prevTheta = 0.0;
            double prevG = G(prevTheta);

            for (int i = 1; i <= N; i++)
            {
                double theta = i * step;
                double g = G(theta);

                // Sign change: bisection refine.
                if (prevG * g < 0)
                {
                    double lo = prevTheta, hi = theta;
                    double glo = prevG;
                    for (int k = 0; k < 60; k++)
                    {
                        double mid = 0.5 * (lo + hi);
                        double gmid = G(mid);
                        if (gmid == 0) { lo = hi = mid; break; }
                        if (glo * gmid < 0) { hi = mid; }
                        else { lo = mid; glo = gmid; }
                    }
                    hits.Add(0.5 * (lo + hi));
                }
                else if (Math.Abs(g) < eps && Math.Abs(prevG) < eps)
                {
                    // Both samples near zero: tangent root, or a flat zero region.
                    // Record the midpoint; the caller dedups.
                    hits.Add(0.5 * (prevTheta + theta));
                }

                prevTheta = theta;
                prevG = g;
            }

            // Dedup within eps and sort (the wrap-around can put the last root
            // before the first; normalize and sort).
            hits.Sort();
            var deduped = new List<double>();
            const double dedupeTol = 1e-6;
            foreach (double h in hits)
            {
                if (deduped.Count == 0 || Math.Abs(h - deduped[deduped.Count - 1]) > dedupeTol)
                    deduped.Add(h);
            }
            if (deduped.Count > 1 && (2.0 * Math.PI - deduped[deduped.Count - 1] + deduped[0]) < dedupeTol)
            {
                deduped[0] = 0.0;
                deduped.RemoveAt(deduped.Count - 1);
            }
            return deduped;
        }


        private  static void  GetCircleEllipseIntersectionParameters(Vector2 circleCenter, float circleRadius, 
            float circleStartAngle, float circleEndAngle,
            Vector2 ellipseCenter, float ellipseMajorAxis, float ellipseMinorAxis, 
            float ellipseRotationAngle,
            float ellipseStartParameter, float ellipseEndParameter,
            out List<double> circle_intersection_param_theta,
            out List<double> ellipse_intersection_param_u,
            out List<Vector2> intersection_points,
            double eps = 1e-6)
        {
            
            // const double PT_TOL = 1e-6;   // tolerance for deduping near-duplicate points

            // Local lists — these are what TryHit appends to.
            var tCircle = new List<double>();
            var tEllipse = new List<double>();
            var pointsList = new List<Vector2>();

            var thetas = SolveCircleEllipse(
                circleCenter, circleRadius,
                ellipseCenter, ellipseMajorAxis, ellipseMinorAxis, ellipseRotationAngle, eps);

            // Sweeps (CCW).
            const double TWO_PI = 2.0 * Math.PI;
            double ANG_EPS = eps;   // angular tolerance, radians


            double rawsweepCircle = (double)circleEndAngle - (double)circleStartAngle;
            double sweepCircle;
            if (Math.Abs(rawsweepCircle) >= TWO_PI - ANG_EPS)
            {
                // One full turn (or more) — a closed loop.
                sweepCircle = TWO_PI;
            }
            else
            {
                sweepCircle = rawsweepCircle % TWO_PI; // (-2π, 2π)
                if (sweepCircle <= 0.0) sweepCircle += TWO_PI;// (0, 2π]
            }


            double rawsweepEllipse = (double)ellipseEndParameter - (double)ellipseStartParameter;
            double sweepEllipse;
            if (Math.Abs(rawsweepEllipse) >= TWO_PI - ANG_EPS)
            {
                // One full turn (or more) — a closed loop.
                sweepEllipse = TWO_PI;
            }
            else
            {
                sweepEllipse = rawsweepEllipse % TWO_PI; // (-2π, 2π)
                if (sweepEllipse <= 0.0) sweepEllipse += TWO_PI;// (0, 2π]
            }


            double cosR = Math.Cos(ellipseRotationAngle), sinR = Math.Sin(ellipseRotationAngle);
            double ux = cosR, uy = sinR;
            double vx = -sinR, vy = cosR;


            foreach (double theta in thetas)
            {
                // Circle filter and native parameter.
                double nativeCircle = circleStartAngle + NormalizeCCW(theta - circleStartAngle);
                if (nativeCircle > circleStartAngle + sweepCircle + ANG_EPS) continue;

                double px = circleCenter.X + circleRadius * Math.Cos(theta);
                double py = circleCenter.Y + circleRadius * Math.Sin(theta);

                // Ellipse eccentric anomaly from the point (in local frame).
                double ex = px - ellipseCenter.X, ey = py - ellipseCenter.Y;
                double pu = ex * ux + ey * uy;
                double pv = ex * vx + ey * vy;
                double ang = Math.Atan2(pv / ellipseMinorAxis, pu / ellipseMajorAxis);
                if (ang < 0) ang += TWO_PI;

                double nativeEllipse = ellipseStartParameter + NormalizeCCW(ang - ellipseStartParameter);
                if (nativeEllipse > ellipseStartParameter + sweepEllipse + ANG_EPS) continue;

                // Ellipse point at nativeEllipse (for shared midpoint).
                double ePx = ellipseCenter.X + ellipseMajorAxis * Math.Cos(nativeEllipse) * ux
                                               + ellipseMinorAxis * Math.Sin(nativeEllipse) * vx;
                double ePy = ellipseCenter.Y + ellipseMajorAxis * Math.Cos(nativeEllipse) * uy
                                               + ellipseMinorAxis * Math.Sin(nativeEllipse) * vy;
                Vector2 P_ellipse = new Vector2((float)ePx, (float)ePy);
                Vector2 P_circle = new Vector2((float)px, (float)py);
                Vector2 P_shared = new Vector2(0.5f * (P_circle.X + P_ellipse.X),
                                               0.5f * (P_circle.Y + P_ellipse.Y));

                tCircle.Add(nativeCircle);
                tEllipse.Add(nativeEllipse);
                pointsList.Add(P_shared);
            }

            circle_intersection_param_theta = tCircle;
            ellipse_intersection_param_u = tEllipse;
            intersection_points = pointsList;
        }

        #endregion



        #region "Ellipse - Ellipse Helper Functions"

        /// <summary>
        /// Finds intersections of two ellipses by parameterizing the first ellipse
        /// by its eccentric anomaly u and finding zeros of the second ellipse's
        /// implicit function along that curve.
        /// Returns eccentric anomalies u on ellipse 1, sorted ascending, deduped.
        /// </summary>
        private static List<double> SolveEllipseEllipse(
            Vector2 c1, double a1, double b1, double rot1,
            Vector2 c2, double a2, double b2, double rot2,
            double eps = 1e-6)
        {
            var hits = new List<double>();
            if (a1 < eps || b1 < eps || a2 < eps || b2 < eps) return hits;

            // Ellipse 1 frame
            double cos1 = Math.Cos(rot1), sin1 = Math.Sin(rot1);
            double u1x = cos1, u1y = sin1;
            double v1x = -sin1, v1y = cos1;

            // Ellipse 2 frame
            double cos2 = Math.Cos(rot2), sin2 = Math.Sin(rot2);
            double u2x = cos2, u2y = sin2;
            double v2x = -sin2, v2y = cos2;

            double a2sq = a2 * a2, b2sq = b2 * b2;

            // Point on ellipse 1 at eccentric anomaly u
            void E1(double u, out double px, out double py)
            {
                px = c1.X + a1 * Math.Cos(u) * u1x + b1 * Math.Sin(u) * v1x;
                py = c1.Y + a1 * Math.Cos(u) * u1y + b1 * Math.Sin(u) * v1y;
            }

            // Implicit function of ellipse 2 evaluated at a world point.
            double F2(double px, double py)
            {
                double ex = px - c2.X, ey = py - c2.Y;
                double lu = ex * u2x + ey * u2y;
                double lv = ex * v2x + ey * v2y;
                return ((lu * lu) / a2sq) + ((lv * lv) / b2sq) - 1.0;
            }

            // g(u) = F2(E1(u))
            double G(double u)
            {
                E1(u, out double px, out double py);
                return F2(px, py);
            }

            const int N = 1024;   // two ellipses can have 4 roots; use denser sampling than circle-ellipse
            double step = 2.0 * Math.PI / N;
            double prevU = 0.0;
            double prevG = G(prevU);

            for (int i = 1; i <= N; i++)
            {
                double u = i * step;
                double g = G(u);

                if (prevG * g < 0)
                {
                    double lo = prevU, hi = u, glo = prevG;
                    for (int k = 0; k < 60; k++)
                    {
                        double mid = 0.5 * (lo + hi);
                        double gmid = G(mid);

                        if (Math.Abs(gmid) < 1e-15) 
                        { 
                            lo = hi = mid; break; 
                        }

                        if (glo * gmid < 0)
                        {
                            hi = mid;
                        }
                        else 
                        { 
                            lo = mid; 
                            glo = gmid; 
                        }
                    }
                    hits.Add(0.5 * (lo + hi));
                }
                // Tangencies not detected — documented as unsupported.

                //else if (Math.Abs(g) < eps && Math.Abs(prevG) < eps)
                //{
                   
                //    hits.Add(0.5 * (prevU + u));   // tangent root
                //}

                prevU = u;
                prevG = g;
            }

            // Normalize, dedupe, merge wrap pair.
            for (int i = 0; i < hits.Count; i++)
            {
                double h = hits[i] % (2.0 * Math.PI);
                hits[i] = h < 0 ? h + 2.0 * Math.PI : h;
            }
            hits.Sort();

            var deduped = new List<double>();
            const double dedupeTol = 1e-6;
            foreach (double h in hits)
            {
                if (deduped.Count == 0 || Math.Abs(h - deduped[deduped.Count - 1]) > dedupeTol)
                    deduped.Add(h);
            }
            if (deduped.Count > 1 && (2.0 * Math.PI - deduped[deduped.Count - 1] + deduped[0]) < dedupeTol)
            {
                deduped[0] = 0.0;
                deduped.RemoveAt(deduped.Count - 1);
            }

            return deduped;

        }



        public static void GetEllipseEllipseIntersectionParameters(Vector2 center1, float a1, float b1, float rotation1,
                                            float startParam1, float endParam1,
                                            Vector2 center2, float a2, float b2, float rotation2,
                                            float startParam2, float endParam2,
                                             out List<double> t1, out List<double> t2,
                                             out List<Vector2> pts,
                                             double eps = 1e-6)
        {

            // const double PT_TOL = 1e-6;   // tolerance for deduping near-duplicate points

            // Local lists — these are what TryHit appends to.
            var tEllipse1 = new List<double>();
            var tEllipse2 = new List<double>();
            var pointsList = new List<Vector2>();

            var us = SolveEllipseEllipse(
                center1, a1, b1, rotation1,
                center2, a2, b2, rotation2, eps);

            if (us.Count == 0)
            {
                t1 = tEllipse1;
                t2 = tEllipse2;
                pts = pointsList;
                return;
            }

            // Ellipse 1 frame.
            double cos1 = Math.Cos(rotation1), sin1 = Math.Sin(rotation1);
            double u1x = cos1, u1y = sin1, v1x = -sin1, v1y = cos1;

            // Ellipse 2 frame.
            double cos2 = Math.Cos(rotation2), sin2 = Math.Sin(rotation2);
            double u2x = cos2, u2y = sin2, v2x = -sin2, v2y = cos2;

            // Sweeps.
            const double TWO_PI = 2.0 * Math.PI;
            double ANG_EPS = eps;   // angular tolerance, radians

            double rawsweep1 = (double)endParam1 - (double)startParam1;
            double sweep1;
            if (Math.Abs(rawsweep1) >= TWO_PI - ANG_EPS)
            {
                // One full turn (or more) — a closed loop.
                sweep1 = TWO_PI;
            }
            else
            {
                sweep1 = rawsweep1 % TWO_PI; // (-2π, 2π)
                if (sweep1 <= 0.0) sweep1 += TWO_PI;// (0, 2π]
            }

            double rawsweep2 = (double)endParam2 - (double)startParam2;
            double sweep2;
            if (Math.Abs(rawsweep2) >= TWO_PI - ANG_EPS)
            {
                // One full turn (or more) — a closed loop.
                sweep2 = TWO_PI;
            }
            else
            {
                sweep2 = rawsweep2 % TWO_PI; // (-2π, 2π)
                if (sweep2 <= 0.0) sweep2 += TWO_PI;// (0, 2π]
            }


            foreach (double u in us)
            {
                // Ellipse-1 native parameter (unrolled).
                double nativeU1 = startParam1 + NormalizeCCW(u - startParam1);
                if (nativeU1 > startParam1 + sweep1 + ANG_EPS) continue;

                double px = center1.X + a1 * Math.Cos(u) * u1x + b1 * Math.Sin(u) * v1x;
                double py = center1.Y + a1 * Math.Cos(u) * u1y + b1 * Math.Sin(u) * v1y;

                // Ellipse-2 eccentric anomaly from the point (in local frame).
                double ex = px - center2.X, ey = py - center2.Y;
                double pu = ex * u2x + ey * u2y;
                double pv = ex * v2x + ey * v2y;
                double ang = Math.Atan2(pv / b2, pu / a2);
                if (ang < 0) ang += TWO_PI;

                double nativeU2 = startParam2 + NormalizeCCW(ang - startParam2);
                if (nativeU2 > startParam2 + sweep2 + ANG_EPS) continue;

                // Ellipse-2 point at nativeU2 (for shared midpoint).
                double px2 = center2.X + a2 * Math.Cos(nativeU2) * u2x + b2 * Math.Sin(nativeU2) * v2x;
                double py2 = center2.Y + a2 * Math.Cos(nativeU2) * u2y + b2 * Math.Sin(nativeU2) * v2y;
                Vector2 P_shared = new Vector2(0.5f * ((float)px + (float)px2),
                                               0.5f * ((float)py + (float)py2));

                tEllipse1.Add(nativeU1);
                tEllipse2.Add(nativeU2);
                pointsList.Add(P_shared);
            }


            t1 = tEllipse1;
            t2 = tEllipse2;
            pts = pointsList;

        }


        #endregion


        #region "Spline - Spline Helper Functions"

        // Proper crossing: interiors of both segments intersect at a point.
        // Returns false if they share an endpoint or are collinear-overlapping.
        private static bool ProperSegmentsIntersect(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2, double tol = 1e-9)
        {
            // Standard orientation test.
            double d1 = Cross(q2 - q1, p1 - q1);
            double d2 = Cross(q2 - q1, p2 - q1);
            double d3 = Cross(p2 - p1, q1 - p1);
            double d4 = Cross(p2 - p1, q2 - p1);

            // Endpoint contact: reject.
            if (Math.Abs(d1) < tol || Math.Abs(d2) < tol || Math.Abs(d3) < tol || Math.Abs(d4) < tol)
                return false;

            // Proper crossing: d1, d2 have opposite signs; d3, d4 have opposite signs.
            return (d1 * d2 < 0) && (d3 * d4 < 0);
        }

        private static double Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;


        private static Vector2 eval_spline(int degree, bool isPeriodic, bool isRational,
            List<double> weights, List<double> knots,
            List<Vector2> controlPoints, double u)
        {
            int p = degree;
            int n = controlPoints.Count - 1;   // highest control point index
            // var knots = s.knots;

            // Clamp u into the valid domain. For a clamped spline the valid domain is
            // [knots[p], knots[n+1]]. For periodic splines we wrap into the same range.
            double uMin = knots[p];
            double uMax = knots[n + 1];

            if (isPeriodic)
            {
                double span = uMax - uMin;
                if (span <= 0) return controlPoints[0];
                u = uMin + ((u - uMin) % span + span) % span;
            }
            else
            {
                if (u < uMin) u = uMin;
                if (u > uMax) u = uMax;
            }

            // Find knot span k such that knots[k] <= u < knots[k+1]
            // (with the standard special case at the right end: k = n).
            int k = p;
            if (u >= uMax) k = n;
            else
            {
                // binary search for speed; linear is fine for small control counts
                int lo = p, hi = n + 1;
                while (hi - lo > 1)
                {
                    int mid = (lo + hi) >> 1;
                    if (u < knots[mid]) hi = mid; else lo = mid;
                }
                k = lo;
            }

            // Copy the p+1 control points (homogeneous) into d[]
            int m = p + 1;
            var dx = new double[m];
            var dy = new double[m];
            var dw = new double[m];

            for (int j = 0; j < m; j++)
            {
                int idx = k - p + j;
                double w = isRational ? weights[idx] : 1.0;
                dx[j] = controlPoints[idx].X * w;
                dy[j] = controlPoints[idx].Y * w;
                dw[j] = w;
            }

            // De Boor recursion
            for (int r = 1; r <= p; r++)
            {
                for (int j = p; j >= r; j--)
                {
                    int i = j + k - p;
                    double denom = knots[i + p - r + 1] - knots[i];
                    double alpha = denom == 0.0 ? 0.0 : (u - knots[i]) / denom;

                    dx[j] = (1.0 - alpha) * dx[j - 1] + alpha * dx[j];
                    dy[j] = (1.0 - alpha) * dy[j - 1] + alpha * dy[j];
                    dw[j] = (1.0 - alpha) * dw[j - 1] + alpha * dw[j];
                }
            }

            double wf = dw[p];
            if (isRational && Math.Abs(wf) > 1e-12)
                return new Vector2((float)(dx[p] / wf), (float)(dy[p] / wf));
            else
                return new Vector2((float)dx[p], (float)dy[p]);
        }


        private static bool DoesSplineSelfIntersect(int degree, bool isPeriodic, bool isRational,
            List<double> weights, List<double> knots,
            List<Vector2> controlPoints)
        {
            // ---- Fast reject: self-intersecting control polygon implies self-intersecting spline ----
            int cpCount = controlPoints.Count;
            for (int i = 0; i < cpCount - 1; i++)
            {
                for (int j = i + 2; j < cpCount - 1; j++)
                {
                    if (isPeriodic && i == 0 && j == cpCount - 2) continue;   // wrap-around

                    if (ProperSegmentsIntersect( controlPoints[i], controlPoints[i + 1],
                        controlPoints[j], controlPoints[j + 1]))
                        return true;
                }
            }

            // ---- Main check: sample the spline densely ----
            int n = Math.Max(256, 16 * cpCount);
            var splinePoints = new List<Vector2>(n);

            int p = degree;
            int nCp = controlPoints.Count - 1;
            double uMin = knots[p];
            double uMax = knots[nCp + 1];
            double span = uMax - uMin;

            for (int i = 0; i < n; i++)
            {
                double u = uMin + span * ((double)i / (n - 1.0));
                splinePoints.Add(eval_spline(degree, isPeriodic, isRational, weights, knots, controlPoints, u));
            }

            int maxSegments = n - 1;
            for (int i = 0; i < maxSegments; i++)
            {
                Vector2 p1 = splinePoints[i];
                Vector2 p2 = splinePoints[i + 1];
                for (int j = i + 2; j < maxSegments; j++)
                {
                    if (isPeriodic && i == 0 && j == maxSegments - 1) continue;   // wrap-around

                    Vector2 q1 = splinePoints[j];
                    Vector2 q2 = splinePoints[j + 1];

                    if (ProperSegmentsIntersect(p1, p2, q1, q2))
                    {
                        return true;
                    }
                        //__________________
                }
            }
            return false;
        }



        private static void DedupeIntersectionParams(List<double> tLine, List<double> tSpline,
            List<Vector2> points, double tol = 1e-9)
        {
            // Dedupe by spline parameter (same u means same physical point).
            // More robust than deduping by tLine, because two near-equal tLine values
            // can come from distinct nearby intersections on a wiggly spline.
            var items = new List<(double tL, double tS, Vector2 p)>();

            for (int i = 0; i < tLine.Count; i++)
            {
                items.Add((tLine[i], tSpline[i], points[i]));
            }


            items.Sort((a, b) =>
            {
                int c = a.tL.CompareTo(b.tL);
                return c != 0 ? c : a.tS.CompareTo(b.tS);
            });

            var deduped = new List<(double tL, double tS, Vector2 p)>();
            foreach (var it in items)
            {
                if (deduped.Count > 0 && Math.Abs(it.tS - deduped[deduped.Count - 1].tS) <= tol)
                    continue;  // near-duplicate in spline parameter; keep first
                deduped.Add(it);
            }


            tLine.Clear(); tSpline.Clear(); points.Clear();
            foreach (var it in deduped) 
            { 
                tLine.Add(it.tL); tSpline.Add(it.tS); points.Add(it.p); 
            }

        }


        private static void SortByLineParam(List<double> tLine, List<double> tSpline,
             List<Vector2> points)
        {
            var items = new List<(double tL, double tS, Vector2 p)>();
            for (int i = 0; i < tLine.Count; i++)
            {
                items.Add((tLine[i], tSpline[i], points[i]));
            }


            items.Sort((a, b) =>
            {
                int c = a.tL.CompareTo(b.tL);
                return c != 0 ? c : a.tS.CompareTo(b.tS);
            });


            tLine.Clear(); tSpline.Clear(); points.Clear();

            foreach (var it in items) 
            { 
                tLine.Add(it.tL); tSpline.Add(it.tS); points.Add(it.p); 
            }

        }



        private static void GetLineSplineIntersectionParameters(
            Vector2 lineStartPt, Vector2 lineEndPt,
            int degree, bool isPeriodic, bool isRational,
            List<double> weights, List<double> knots,
            List<Vector2> controlPoints,
            out List<double> line_intersection_param_t,
            out List<double> spline_intersection_param_t,
             out List<Vector2> intersection_points)
        {
            line_intersection_param_t = new List<double>();
            spline_intersection_param_t = new List<double>();
            intersection_points = new List<Vector2>();

            int cpCount = controlPoints.Count;
            int n = Math.Max(256, 16 * cpCount);

            int p = degree;
            int nCp = controlPoints.Count - 1;
            double uMin = knots[p];
            double uMax = knots[nCp + 1];
            double span = uMax - uMin;

            // ---- 1. Sample the spline into a polyline, keeping parameters ----
            var splinePoints = new List<Vector2>(n);
            var splineParams = new List<double>(n);
            for (int i = 0; i < n; i++)
            {
                double u = uMin + span * ((double)i / (n - 1.0));
                splineParams.Add(u);
                splinePoints.Add(eval_spline(degree, isPeriodic, isRational, weights, knots, controlPoints, u));
            }

            // ---- 2. Intersect each polyline segment with the line segment ----
            Vector2 lineDir = lineEndPt - lineStartPt;
            double lineLen2 = lineDir.X * lineDir.X + lineDir.Y * lineDir.Y;
            if (lineLen2 < 1e-24)
            {
                // Degenerate line; no intersections.
                return;
            }

            for (int i = 0; i < n - 1; i++)
            {
                Vector2 P = splinePoints[i];
                Vector2 Q = splinePoints[i + 1];
                Vector2 PQ = Q - P;

                // Solve: lineStart + tLine * lineDir = P + alpha * PQ
                // Two equations, two unknowns (tLine, alpha).
                double denom = lineDir.X * PQ.Y - lineDir.Y * PQ.X;   // = cross(lineDir, PQ)
                if (Math.Abs(denom) < 1e-15)
                    continue;   // parallel or degenerate segment

                Vector2 AP = P - lineStartPt;
                double tLine = (AP.X * PQ.Y - AP.Y * PQ.X) / denom;
                double alpha = (AP.X * lineDir.Y - AP.Y * lineDir.X) / denom;

                // Reject if outside either segment.
                if (tLine < -1e-12 || tLine > 1.0 + 1e-12) continue;
                if (alpha < -1e-12 || alpha > 1.0 + 1e-12) continue;

                // Clamp small numerical overshoots.
                if (tLine < 0.0) tLine = 0.0;
                if (tLine > 1.0) tLine = 1.0;
                if (alpha < 0.0) alpha = 0.0;
                if (alpha > 1.0) alpha = 1.0;

                // Shared point: midpoint of line-side and polyline-side evaluations.
                // This is the point BOTH sides will use as their endpoint after the split.
                Vector2 P_line = lineStartPt + (float)tLine * lineDir;
                Vector2 P_spline = P + (float)alpha * PQ;
                Vector2 P_shared = 0.5f * (P_line + P_spline);


                // Map alpha ∈ [0, 1] on segment i to spline parameter.
                double uHit = splineParams[i] + alpha * (splineParams[i + 1] - splineParams[i]);
                double tSplineNorm = (uHit - uMin) / span;   // ∈ [0, 1]

                line_intersection_param_t.Add(tLine);
                spline_intersection_param_t.Add(tSplineNorm);
                intersection_points.Add(P_shared);
            }

            // ---- 3. Dedupe near-identical intersections ----
            // Two consecutive polyline segments meeting at a vertex can both report the
            // same hit (when the intersection is exactly at a sample point). Also, the
            // end of segment i and start of segment i+1 can both register alpha ≈ 1 and
            // alpha ≈ 0 for the same vertex.
            DedupeIntersectionParams(line_intersection_param_t, spline_intersection_param_t, intersection_points);

            // ---- 4. Sort by line parameter (stable order for downstream) ----
            SortByLineParam(line_intersection_param_t, spline_intersection_param_t, intersection_points);
        }



        #endregion

    }
}
