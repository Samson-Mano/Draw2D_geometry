using OpenTK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface_ver2.src.model_store.model_objects
{
    public class NodeDataStore
    {
        public int NodeId { get; private set; } = -1;  // unique identifier for the node

        public Vector2 NodePoint { get; private set; } = new Vector2(0.0f, 0.0f);  // coordinates of the node

        public List<int> OutgoingHalfEdgeIds { get; set; } = new List<int>();  // list of outgoing half-edge IDs from this node

        public NodeDataStore(int nodeId, Vector2 nodePoint)
        {
            NodeId = nodeId;
            NodePoint = nodePoint;
            OutgoingHalfEdgeIds = new List<int>();

            // OutgoingHalfEdgeIds will be populated later when half-edges are created and associated with this node.
        }


    }
}
