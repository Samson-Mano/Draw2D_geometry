using dxf_to_surface_ver2.src.events_handler;
using dxf_to_surface_ver2.src.global_variables;
using dxf_to_surface_ver2.src.model_store.model_objects;
using OpenTK;
using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace dxf_to_surface_ver2.src.model_store.drawing_objects
{
    public class DrawingDataStore
    {
        public DrawingPointListStore PointData { get; set; } = new DrawingPointListStore();

        public DrawingEdgeListStore EdgeData { get; set; } = new DrawingEdgeListStore();

        public DrawingSurfaceListStore SurfaceData { get; set; } = new DrawingSurfaceListStore();

        public DrawingLabelListStore LabelData { get; set; } = new DrawingLabelListStore();


        // Edge points dictionary to store the points for each edge (keyed by edge ID)
        Dictionary<int, List<Vector2>> edgePointsDict = new Dictionary<int, List<Vector2>>();


       //  public HashSet<int> selectedNodeIds = new HashSet<int>();

       // public HashSet<int> selectedEdgeIds = new HashSet<int>();

        // public HashSet<int> selectedSurfaceIds = new HashSet<int>();


        public DrawingDataStore(PlanarGraphStore planarGraph)
        {
            // Initialize the drawing data store
            PointData = new DrawingPointListStore();
            EdgeData = new DrawingEdgeListStore();
            SurfaceData = new DrawingSurfaceListStore();
            LabelData = new DrawingLabelListStore();

            //____________________________________________________________________________________
            // Create the drawing data from the planar graph
            string labelText = "";
            Vector2 labelPosition = new Vector2(0.0f, 0.0f);
            Vector3 labelColor = new Vector3(1.0f, 1.0f, 1.0f);

            // 1. Create points from nodes
            foreach (NodeDataStore node in planarGraph.NodeDatas.Values)
            {
                PointData.AddPoint(node.NodeId, node.NodePoint);

                //_____________________________________________________________________________________
                // Add node labels
                labelText = node.NodeId.ToString();
                labelPosition = node.NodePoint;
                labelColor = gvariables_static.ColorUtils.get_PtColor();

                LabelData.AddDrawingLabel(labelText, labelPosition, labelColor);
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

                    //_____________________________________________________________________________________
                    // Add line labels
                    labelText = "LineID:" + pData.PId.ToString();
                    labelPosition = (pData.LineData.LineStartPt + pData.LineData.LineEndPt) * 0.5f;
                    labelColor = gvariables_static.ColorUtils.get_LineColor();

                    LabelData.AddDrawingLabel(labelText, labelPosition, labelColor);
                }
                else if (pData.PKind == PrimitiveKind.Circle)
                {
                    int SegmentCount = 0;
                    if (pData.CircleData.CurveType == ArcType.Full)
                    {
                        // Full circle case
                        SegmentCount = PrimitiveUtils.TessalateCircularArc(pData.CircleData.CircleRadius, 2.0 * Math.PI);

                    }
                    else if (pData.CircleData.CurveType == ArcType.Arc)
                    {
                        // Circular arc case
                        double sweepAngle = PrimitiveUtils.CCWSweep(pData.CircleData.StartAngle, pData.CircleData.EndAngle);
                        SegmentCount = PrimitiveUtils.TessalateCircularArc(pData.CircleData.CircleRadius, sweepAngle);

                    }

                    double param_t_interval = 1.0 / (SegmentCount - 1);

                    for (int i = 0; i < SegmentCount; i++)
                    {
                        double t = i * param_t_interval;
                        Vector2 pointOnCircle = pData.PointAt(t, false);
                        edgePoints.Add(pointOnCircle);
                    }

                    // Add to the dictionary of edge points
                    edgePointsDict.Add(pData.PId, edgePoints);

                    EdgeData.AddEdge(pData.PId, edgePoints);

                    //_____________________________________________________________________________________
                    // Add circle labels
                    labelText = "CircleID:" + pData.PId.ToString();
                    int midIndex = (int)(edgePoints.Count / 2.0f);
                    labelPosition = edgePoints[midIndex];
                    labelColor = gvariables_static.ColorUtils.get_CircleColor();

                    LabelData.AddDrawingLabel(labelText, labelPosition, labelColor);
                }
                else if (pData.PKind == PrimitiveKind.Ellipse)
                {
                    int SegmentCount = 0;
                    if (pData.EllipseData.CurveType == ArcType.Full)
                    {
                        // Full ellipse case
                        SegmentCount = PrimitiveUtils.TessalateEllipticalArc(pData.EllipseData.EllipseMajorRadius,
                            pData.EllipseData.EllipseMinorRadius, 2.0 * Math.PI);


                    }
                    else if (pData.EllipseData.CurveType == ArcType.Arc)
                    {
                        // Elliptical arc case
                        double sweepAngle = PrimitiveUtils.CCWSweep(pData.EllipseData.StartAngle, pData.EllipseData.EndAngle);
                        SegmentCount = PrimitiveUtils.TessalateEllipticalArc(pData.EllipseData.EllipseMajorRadius,
                            pData.EllipseData.EllipseMinorRadius, sweepAngle);

                    }

                    double param_t_interval = 1.0 / (SegmentCount - 1);

                    for (int i = 0; i < SegmentCount; i++)
                    {
                        double t = i * param_t_interval;
                        Vector2 pointOnEllipse = pData.PointAt(t, false);
                        edgePoints.Add(pointOnEllipse);
                    }


                    // Add to the dictionary of edge points
                    edgePointsDict.Add(pData.PId, edgePoints);

                    EdgeData.AddEdge(pData.PId, edgePoints);

                    //_____________________________________________________________________________________
                    // Add ellipse labels
                    labelText = "EllipseID:" + pData.PId.ToString();
                    int midIndex = (int)(edgePoints.Count / 2.0f);
                    labelPosition = edgePoints[midIndex];
                    labelColor = gvariables_static.ColorUtils.get_EllipseColor();

                    LabelData.AddDrawingLabel(labelText, labelPosition, labelColor);
                }
                else if (pData.PKind == PrimitiveKind.Spline)
                {
                    // Spline case
                    double arcLength = pData.SplineData.GetArcLength();

                    double Rmin = pData.SplineData.EstimateMinCurvatureRadius(samples: 32);
                    double conservativeR = Rmin * 0.8;      // safety margin for unsampled peaks

                    int SegmentCount = PrimitiveUtils.TessalateSplineArc(arcLength, conservativeR);

                    double param_t_interval = 1.0 / (SegmentCount - 1);

                    for (int i = 0; i < SegmentCount; i++)
                    {
                        double t = i * param_t_interval;
                        Vector2 pointOnEllipse = pData.PointAt(t, false);
                        edgePoints.Add(pointOnEllipse);
                    }

                    // Add to the dictionary of edge points
                    edgePointsDict.Add(pData.PId, edgePoints);

                    EdgeData.AddEdge(pData.PId, edgePoints);

                    //_____________________________________________________________________________________
                    // Add spline labels
                    labelText = "SplineID:" + pData.PId.ToString();
                    int midIndex = (int)(edgePoints.Count / 2.0f);
                    labelPosition = edgePoints[midIndex];
                    labelColor = gvariables_static.ColorUtils.get_SplineColor();

                    LabelData.AddDrawingLabel(labelText, labelPosition, labelColor);
                }

            }


            // 3. Create surfaces from Regions
            foreach (RegionStore region in planarGraph.RegionDatas.Values)
            {
                int regionId = region.RegionId;
                IReadOnlyList<int> OuterRingHalfEdgeIds = region.OuterRingHalfEdgeIds;
                IReadOnlyList<IReadOnlyList<int>> InnerRingHalfEdgeIds = region.InnerRingHalfEdgeIds;

                //1. Create the vertices forming the outer boundary of the region
                List<Vector2> outerBoundaryVertices = new List<Vector2>();

                foreach (int halfEdgeId in OuterRingHalfEdgeIds)
                {
                    HalfEdgeStore he = planarGraph.HalfEdgeDatas[halfEdgeId];
                    // PrimitiveDataStore pData = planarGraph.PrimitiveDatas[he.EdgePrimitiveId];

                    // Create a copy of the edge points to avoid modifying the original list
                    List<Vector2> edgePoints = new List<Vector2>(edgePointsDict[he.EdgePrimitiveId]);

                    if (he.IsReversed)
                    {
                        edgePoints.Reverse();
                    }

                    // Remove the first point to avoid duplication with the previous edge's last point 
                    edgePoints.RemoveAt(0);

                    // Add the edge points to the outer boundary vertices
                    outerBoundaryVertices.AddRange(edgePoints);
                }


                // 2. Create the vertices forming the inner boundaries (holes) of the region
                List<List<Vector2>> innerBoundaryVerticesList = new List<List<Vector2>>();

                foreach (IReadOnlyList<int> innerRingHalfEdgeIds in InnerRingHalfEdgeIds)
                {
                    List<Vector2> innerBoundaryVertices = new List<Vector2>();
                    foreach (int halfEdgeId in innerRingHalfEdgeIds)
                    {
                        HalfEdgeStore he = planarGraph.HalfEdgeDatas[halfEdgeId];
                        // PrimitiveDataStore pData = planarGraph.PrimitiveDatas[he.EdgePrimitiveId];

                        // Create a copy of the edge points to avoid modifying the original list
                        List<Vector2> edgePoints = new List<Vector2>(edgePointsDict[he.EdgePrimitiveId]);

                        if (he.IsReversed)
                        {
                            edgePoints.Reverse();
                        }

                        // Remove the first point to avoid duplication with the previous edge's last point 
                        edgePoints.RemoveAt(0);

                        // Add the edge points to the inner boundary vertices
                        innerBoundaryVertices.AddRange(edgePoints);
                    }
                    innerBoundaryVerticesList.Add(innerBoundaryVertices);
                }

                SurfaceData.AddSurface(regionId, outerBoundaryVertices, innerBoundaryVerticesList);
            }




            // Update the Drawing Buffers
            PointData.UpdateBuffers();
            EdgeData.UpdateBuffers();
            LabelData.UpdateBuffers();
            SurfaceData.UpdateBuffers();

        }






        public void PaintDrawing()
        {
            // Paint the drawing data
            SurfaceData.PaintSurfaces();
            EdgeData.PaintEdges();
            PointData.PaintPoints();
            LabelData.PaintLabels();

        }


        public void update_openTK_uniforms(drawing_events graphic_events_control)
        {
            PointData.update_openTK_uniforms(graphic_events_control);
            EdgeData.update_openTK_uniforms(graphic_events_control);
            LabelData.update_openTK_uniforms(graphic_events_control);
            SurfaceData.update_openTK_uniforms(graphic_events_control);
        }

        public void SelectNodes(Vector2 o_pt, Vector2 c_pt, bool isRightButton, drawing_events graphic_events_control)
        {
            // Perform the Node selection
            // Select the nodes for load or constraint update
            List<int> selected_node_ids = new List<int>();

            // Pre-compute MVP matrix
            Matrix4 mvp = graphic_events_control.projectionMatrix *
                          graphic_events_control.viewMatrix *
                          graphic_events_control.modelMatrix;


            Matrix4 invMVP = Matrix4.Invert(mvp);

            // Transform rectangle corners from screen space to model space
            Vector2 modelCorner1 = TransformToModelSpace(o_pt, invMVP);
            Vector2 modelCorner2 = TransformToModelSpace(c_pt, invMVP);

            bool IsSelectionChanged = false;

            foreach (KeyValuePair<int, DrawingPointStore> pt in PointData.PointList)
            {
                
                // Check if the node is within the selection rectangle or selection circle
                bool IsPointSelected = gvariables_static.isPointSelected(modelCorner1, modelCorner2, pt.Value.PointCoord);

                if (IsPointSelected)
                {
                    selected_node_ids.Add(pt.Key);
                }
            }


            if (isRightButton == false)
            {
                // Add to the selected node list
                int initialCount = this.PointData.selectedNodeIds.Count;
                this.PointData.selectedNodeIds.UnionWith(selected_node_ids);
                IsSelectionChanged = this.PointData.selectedNodeIds.Count != initialCount;
            }
            else
            {
                // Remove from the selected node list
                int initialCount = this.PointData.selectedNodeIds.Count;
                this.PointData.selectedNodeIds.ExceptWith(selected_node_ids);
                IsSelectionChanged = this.PointData.selectedNodeIds.Count != initialCount;
            }

            if(IsSelectionChanged)
            {
                // Update the Selected Node Buffers for rendering
                this.PointData.UpdateSelectedNodeBuffers();
            }


        }


        public void SelectEdges(Vector2 o_pt, Vector2 c_pt, bool isRightButton, drawing_events graphic_events_control)
        {
            // Perform the Edge selection
            // Select the edges for load or constraint update
            List<int> selected_edge_ids = new List<int>();

            // Pre-compute MVP matrix
            Matrix4 mvp = graphic_events_control.projectionMatrix *
                          graphic_events_control.viewMatrix *
                          graphic_events_control.modelMatrix;


            Matrix4 invMVP = Matrix4.Invert(mvp);

            // Transform rectangle corners from screen space to model space
            Vector2 modelCorner1 = TransformToModelSpace(o_pt, invMVP);
            Vector2 modelCorner2 = TransformToModelSpace(c_pt, invMVP);


            bool IsSelectionChanged = false;

            foreach (KeyValuePair<int, List<Vector2>> edgePts in edgePointsDict)
            {
                Vector2 startPt = edgePts.Value.First();

                for (int i = 1; i < edgePts.Value.Count; i++)
                {
                    Vector2 endPt = edgePts.Value[i];
                    bool IsEdgeSelected = false;
                    if (gvariables_static.is_RectangleSelection == true)
                    {
                        // Check if the edge segment intersects with the selection rectangle
                        IsEdgeSelected = gvariables_static.isEdgeIntersectRectangle(modelCorner1, 
                            modelCorner2, startPt, endPt);

                    }
                    else
                    {
                        // Check if the edge segment intersects with the selection circle
                        IsEdgeSelected = gvariables_static.isEdgeIntersectCircle(modelCorner1,
                            modelCorner2, startPt, endPt);
                    }


                    if (IsEdgeSelected)
                    {
                        selected_edge_ids.Add(edgePts.Key);
                        break; // No need to check further segments for this edge
                    }
                    startPt = endPt; // Move to the next segment
                }
            }


            if (isRightButton == false)
            {
                // Add to the selected edge list
                int initialCount = this.EdgeData.selectedEdgeIds.Count;
                this.EdgeData.selectedEdgeIds.UnionWith(selected_edge_ids);
                IsSelectionChanged = this.EdgeData.selectedEdgeIds.Count != initialCount;
            }
            else
            {
                // Remove from the selected edge list
                int initialCount = this.EdgeData.selectedEdgeIds.Count;
                this.EdgeData.selectedEdgeIds.ExceptWith(selected_edge_ids);
                IsSelectionChanged = this.EdgeData.selectedEdgeIds.Count != initialCount;
            }

            if (IsSelectionChanged)
            {
                // Update the Selected Edge Buffers for rendering
                this.EdgeData.UpdateSelectedEdgeBuffers();
            }

        }


        public void ClearSelectedNodes()
        {
            // Clear the selected node IDs
            this.PointData.selectedNodeIds.Clear();
            this.PointData.UpdateSelectedNodeBuffers();

        }


        public void ClearSelectedEdges()
        {
            // Clear the selected edge IDs
            this.EdgeData.selectedEdgeIds.Clear();
            this.EdgeData.UpdateSelectedEdgeBuffers();

        }

        public void ClearSelectedSurfaces()
        {
            // Clear the selected surface IDs
            this.SurfaceData.selectedSurfaceIds.Clear();
            this.SurfaceData.UpdateSelectedSurfaceBuffers();
        }



        // Helper method to transform screen point to model space
        private Vector2 TransformToModelSpace(Vector2 screenPoint, Matrix4 invMVP)
        {
            // Convert to homogeneous coordinates
            Vector4 clipPoint = new Vector4(screenPoint.X, screenPoint.Y, 0.0f, 1.0f);

            // Transform to model space
            Vector4 modelPoint = invMVP * clipPoint;

            // Perspective division (if using perspective projection)
            if (Math.Abs(modelPoint.W) > float.Epsilon)
            {
                modelPoint.X /= modelPoint.W;
                modelPoint.Y /= modelPoint.W;
            }

            return new Vector2(modelPoint.X, modelPoint.Y);
        }



    }
}
