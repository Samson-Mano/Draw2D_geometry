using dxf_to_surface_ver2.src.events_handler;
using dxf_to_surface_ver2.src.model_store.model_objects;
using OpenTK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface_ver2.src.model_store.drawing_objects
{
    public class DrawingDataStore
    {
        public DrawingPointListStore PointData { get; set; } = new DrawingPointListStore();

        public DrawingEdgeListStore EdgeData { get; set; } = new DrawingEdgeListStore();
    
        public DrawingSurfaceListStore SurfaceData { get; set; } = new DrawingSurfaceListStore();


        // Edge points dictionary to store the points for each edge (keyed by edge ID)
        Dictionary<int, List<Vector2>> edgePointsDict = new Dictionary<int, List<Vector2>>();


        public DrawingDataStore(PlanarGraphStore planarGraph)
        {
            // Initialize the drawing data store
            PointData = new DrawingPointListStore();
            EdgeData = new DrawingEdgeListStore();
            SurfaceData = new DrawingSurfaceListStore();

            //____________________________________________________________________________________
            // Create the drawing data from the planar graph

            // 1. Create points from nodes
            foreach (NodeDataStore node in planarGraph.NodeDatas.Values)
            {
                PointData.AddPoint(node.NodeId, node.NodePoint);
                
            }


            edgePointsDict.Clear();
            // 2. Create edges from half-edges
            foreach (PrimitiveDataStore pData in planarGraph.PrimitiveDatas.Values)
            {
                List<Vector2> edgePoints = new List<Vector2>();

                if (pData.PKind == PrimitiveKind.Line)
                {
                    // Straight line case
                    edgePoints.Add(pData.LineData.LineStartPt);
                    edgePoints.Add(pData.LineData.LineEndPt);

                    // Add to the dictionary of edge points
                    edgePointsDict.Add(pData.PId, edgePoints);

                    EdgeData.AddEdge(pData.PId, edgePoints);
                }
                else if (pData.PKind == PrimitiveKind.Circle)
                {
                    int SegmentCount = 0;
                    if (pData.CircleData.Type == ArcType.Full)
                    {
                        // Full circle case
                        SegmentCount = PrimitiveUtils.TessalateCircularArc(pData.CircleData.CircleRadius, 2.0 * Math.PI);

                    }
                    else if(pData.CircleData.Type == ArcType.Arc)
                    {
                        // Circular arc case
                        double sweepAngle = PrimitiveUtils.CCWSweep(pData.CircleData.StartAngle, pData.CircleData.EndAngle);
                        SegmentCount = PrimitiveUtils.TessalateCircularArc(pData.CircleData.CircleRadius, sweepAngle);

                    }

                    double param_t_interval = 1.0 / SegmentCount;

                    for (int i = 0; i < SegmentCount; i++)
                    {
                        double t = i * param_t_interval;
                        Vector2 pointOnCircle = pData.PointAt(t, false);
                        edgePoints.Add(pointOnCircle);
                    }

                    // Add to the dictionary of edge points
                    edgePointsDict.Add(pData.PId, edgePoints);

                    EdgeData.AddEdge(pData.PId, edgePoints);
                }
                else if (pData.PKind == PrimitiveKind.Ellipse)
                {
                    int SegmentCount = 0;
                    if (pData.EllipseData.Type == ArcType.Full)
                    {
                        // Full ellipse case
                        SegmentCount = PrimitiveUtils.TessalateEllipticalArc(pData.EllipseData.EllipseMajorRadius, 
                            pData.EllipseData.EllipseMinorRadius, 2.0 * Math.PI);


                    }
                    else if (pData.EllipseData.Type == ArcType.Arc)
                    {
                        // Elliptical arc case
                        double sweepAngle = PrimitiveUtils.CCWSweep(pData.EllipseData.StartAngle, pData.EllipseData.EndAngle);
                        SegmentCount = PrimitiveUtils.TessalateEllipticalArc(pData.EllipseData.EllipseMajorRadius,
                            pData.EllipseData.EllipseMinorRadius, sweepAngle);

                    }

                    double param_t_interval = 1.0 / SegmentCount;

                    for (int i = 0; i < SegmentCount; i++)
                    {
                        double t = i * param_t_interval;
                        Vector2 pointOnEllipse = pData.PointAt(t, false);
                        edgePoints.Add(pointOnEllipse);
                    }


                    // Add to the dictionary of edge points
                    edgePointsDict.Add(pData.PId, edgePoints);

                    EdgeData.AddEdge(pData.PId, edgePoints);
                }
                else if (pData.PKind == PrimitiveKind.Spline)
                {
                    // Spline case
                    double arcLength = pData.SplineData.GetArcLength();

                    double Rmin = pData.SplineData.EstimateMinCurvatureRadius(samples: 32);
                    double conservativeR = Rmin * 0.8;      // safety margin for unsampled peaks

                    int SegmentCount = PrimitiveUtils.TessalateSplineArc(arcLength, conservativeR);

                    double param_t_interval = 1.0 / SegmentCount;

                    for (int i = 0; i < SegmentCount; i++)
                    {
                        double t = i * param_t_interval;
                        Vector2 pointOnEllipse = pData.PointAt(t, false);
                        edgePoints.Add(pointOnEllipse);
                    }

                    // Add to the dictionary of edge points
                    edgePointsDict.Add(pData.PId, edgePoints);

                    EdgeData.AddEdge(pData.PId, edgePoints);
                }

            }










        }






        public void PaintDrawing()
        {
            // Paint the drawing data
            // SurfaceData.PaintSurfaces();
            EdgeData.PaintEdges();
            PointData.PaintPoints();
            
        }   


        public void update_openTK_uniforms(drawing_events graphic_events_control)
        {
            PointData.update_openTK_uniforms(graphic_events_control);
            EdgeData.update_openTK_uniforms(graphic_events_control);
           // SurfaceData.update_openTK_uniforms(graphic_events_control);
        }



        }
}
