using System.Linq;
using System.Numerics;
using UnityEngine;
using UnityEngine.Assertions;
using Quaternion = UnityEngine.Quaternion;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;

public class DynamicRope : MonoBehaviour
{
    [HideInInspector]
    public HingeJoint2D[] segments;

    private DistanceJoint2D jointBetweenConnectors;

    [Range(0.1f, 20f)]
    public float maxRopeLength = 10f;

    public float segmentLength = 0.5f;

    public GameObject Leader { get; private set; }
    private GameObject belayer;

    private LineRenderer lineRenderer;
    [SerializeField]
    private float ropeWidth = 0.09f;

    [SerializeField]
    private float segmentMass = 0.8f;

    [SerializeField]
    private bool createDistanceJoints = true;

    [Range(0.1f, 2f)]
    [SerializeField]
    private float jointDistanceRatio = 0.5f;

    [Tooltip("Max distance between players and rope length that lead to rope tension")]
    [SerializeField]
    private float maxDifForRopeTension = 0.2f;

    [SerializeField]
    private GameObject ropeAnchor;

    void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.enabled = true;
        lineRenderer.positionCount = 0;
        lineRenderer.startWidth = ropeWidth;
        lineRenderer.endWidth = ropeWidth;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        UpdateRopeRenderer();
    }

    void UpdateRopeRenderer()
    {
        int i = 0;
        if (segments.Length == 0)
        {
            lineRenderer.positionCount = 0;
            lineRenderer.enabled = false;
            return;
        }
        
        lineRenderer.enabled = true;
        lineRenderer.positionCount = segments.Length + 1;
        foreach (HingeJoint2D segment in segments)
        {
            Vector2 segmentPosition = segment.gameObject.transform.position;
            segmentPosition -= (Vector2)segment.transform.right * (segmentLength * 0.5f);
            lineRenderer.SetPosition(i, segmentPosition);
            i++;
        }
        // Add last point at the end of the last segment
        HingeJoint2D lastSegment = segments[segments.Length - 1];
        Vector2 lastPosition = lastSegment.gameObject.transform.position;
        lastPosition += (Vector2)lastSegment.transform.right * (segmentLength * 0.5f);
        lineRenderer.SetPosition(i, lastPosition);
    }


    void OnDrawGizmos()
    {
    }

    public void CreateRope(GameObject leader, GameObject belayer)
    {
        this.Leader = leader;
        this.belayer = belayer;
        IncreaseRope(belayer, true);
    }

    public void IncreaseRope(GameObject requester, bool addSeveralRelatedToDistance = false)
    {
        if (requester != belayer)
        {
            Debug.Log("Cannot increase rope as requester " + requester.name + " is not the belayer");
            return;
        }

        if (segments.Length * segmentLength >= maxRopeLength)
        {
            Debug.Log("Rope reached max length, cannot add more segments");
            return;
        }

        // Compute how many segments to add
        int segmentsToAdd = 1;
        if (addSeveralRelatedToDistance && Leader != null)
        {
            Vector2 firstPos = Leader.transform.position;
            Vector2 lastPos = belayer.transform.position;
            float distance = Vector2.Distance(firstPos, lastPos);
            int targetSegmentCount = Mathf.CeilToInt(distance / segmentLength);
            segmentsToAdd = Mathf.Max(1, targetSegmentCount - segments.Length);
        }

        // If rope is being created, init jointBetweenConnectors
        if (segments.Length == 0 && Leader != null)
        {
            ConnectDistanceJointFromBelayerToLeader(true);
        }

        for (int i = 0; i < segmentsToAdd; i++)
        {
            GameObject connectorObject;
            Vector2 segmentPos;
            Vector2 direction;

            if (segments.Length == 0)
            {
                if (Leader != null)
                {
                    connectorObject = Leader;
                    direction = connectorObject.transform.right;
                    segmentPos = (Vector2)connectorObject.transform.position + 0.5f * segmentLength * direction;
                }
                else
                {
                    // Something wrong here in positioning segment & associated anchor position
                    // TODO: fix that
                    connectorObject = belayer;
                    direction = connectorObject.transform.up * -1f;
                    segmentPos = (Vector2)belayer.transform.position + 0.5f * segmentLength * direction;
                }
            }
            else
            {
                connectorObject = segments[segments.Length - 1].gameObject;
                Vector2 startPoint = connectorObject.transform.position;
                startPoint.x += connectorObject.GetComponent<Collider2D>().bounds.extents.x;
                direction = connectorObject.transform.right;
                Vector2 endPoint = startPoint + 0.5f * segmentLength * direction;
                segmentPos = endPoint;
            }

            GameObject seg = new GameObject("RopeSegment_" + segments.Length);
            seg.layer = LayerMask.NameToLayer("Rope");
            seg.transform.position = segmentPos;
            //seg.transform.rotation = Quaternion.LookRotation(connectorObject.transform.forward, connectorObject.transform.up * -1f);

            var rb = seg.AddComponent<Rigidbody2D>();
            rb.mass = segmentMass;
            rb.gravityScale = 1f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            BoxCollider2D box = seg.AddComponent<BoxCollider2D>();
            box.size = new Vector2(segmentLength, ropeWidth);
            box.isTrigger = true;

            HingeJoint2D newHinge = seg.AddComponent<HingeJoint2D>();
            newHinge.useConnectedAnchor = true;
            Vector2 anchorPos = new Vector2(segmentLength * -0.5f, 0f);
            newHinge.anchor = anchorPos;

            if (segments.Length == 0)
                newHinge.autoConfigureConnectedAnchor = false;
            else
                newHinge.autoConfigureConnectedAnchor = true;

            newHinge.connectedAnchor = Vector2.zero;

            if (segments.Length > 0)
            {
                newHinge.connectedAnchor += direction * connectorObject.GetComponent<Collider2D>().bounds.extents.x;

                // Need to connect last segment to new segment
                HingeJoint2D lastSegment = segments[segments.Length - 1];
                Rigidbody2D lastSegmentRB = lastSegment.GetComponent<Rigidbody2D>();
                newHinge.connectedBody = lastSegmentRB;

                if (createDistanceJoints)
                {
                    var dist = seg.AddComponent<DistanceJoint2D>();
                    dist.autoConfigureDistance = false;
                    dist.connectedBody = lastSegmentRB;
                    dist.distance = jointDistanceRatio * segmentLength;
                    dist.maxDistanceOnly = false;
                }
            }
            else
            {
                // First segment, connect to firstConnector if leader is set
                if (Leader != null)
                {
                    newHinge.connectedBody = Leader.GetComponent<Rigidbody2D>();
                }
                else
                {
                    // Cannot constraint to anything as no leader attached
                    newHinge.useConnectedAnchor = false;
                }

                // Also attach rope collider to attach leader if any
                ropeAnchor.GetComponent<Collider2D>().enabled = true;
                ropeAnchor.transform.SetParent(newHinge.transform);
                ropeAnchor.transform.localPosition = Vector3.zero;
                ropeAnchor.transform.localScale = new Vector3(segmentLength, ropeWidth, 1f);
            }


            // Finally connect lastConnector game Object to the new segment
            HingeJoint2D lastConnectorHinge = belayer.GetComponent<HingeJoint2D>();
            lastConnectorHinge.connectedBody = newHinge.GetComponent<Rigidbody2D>();
            lastConnectorHinge.useConnectedAnchor = true;

            lastConnectorHinge.anchor = Vector2.zero;

            lastConnectorHinge.autoConfigureConnectedAnchor = false;
            lastConnectorHinge.connectedAnchor = new Vector2(segmentLength * 0.5f, 0f);

            // Store new segment
            segments = segments.Append(newHinge).ToArray();

            // Increase global joint distance
            if (jointBetweenConnectors != null)
                jointBetweenConnectors.distance = segmentLength * segments.Length;
        }
    }


    /*public void IncreaseRope(GameObject requester, bool addSeveralRelatedToDistance = false)
    {
        if (requester != belayer)
        {
            Debug.Log("Cannot increase rope as requester " + requester.name + " is not the belayer");
            return;
        }

        if (segments.Length * segmentLength >= maxRopeLength)
        {
            Debug.Log("Rope reached max length, cannot add more segments");
            return;
        }

        // Compute how many segments to add
        int segmentsToAdd = 1;
        if (addSeveralRelatedToDistance && leader != null)
        {
            Vector2 firstPos = leader.transform.position;
            Vector2 lastPos = belayer.transform.position;
            float distance = Vector2.Distance(firstPos, lastPos);
            int targetSegmentCount = Mathf.CeilToInt(distance / segmentLength);
            segmentsToAdd = targetSegmentCount - segments.Length;
        }

        // If rope is being created, init jointBetweenConnectors
        if (segments.Length == 0 && leader != null)
        {
            ConnectDistanceJointFromBelayerToLeader(true);
        }

        for (int i = 0; i < segmentsToAdd; i++)
        {
            GameObject connectorObject;
            Vector2 segmentPos;
            Vector2 direction;

            if (segments.Length == 0)
            {
                if (leader != null)
                {
                    connectorObject = leader;
                    direction = connectorObject.transform.right;
                    segmentPos = (Vector2)connectorObject.transform.position + 0.5f * segmentLength * direction;
                }
                else
                {
                    // Something wrong here in positioning segment & associated anchor position
                    // TODO: fix that
                    connectorObject = belayer;
                    direction = connectorObject.transform.up * -1f;
                    segmentPos = (Vector2)belayer.transform.position + 0.5f * segmentLength * direction;
                }
            }
            else
            {
                connectorObject = segments[segments.Length - 1].gameObject;
                Vector2 startPoint = connectorObject.transform.position;
                startPoint.x += connectorObject.GetComponent<Collider2D>().bounds.extents.x;
                direction = connectorObject.transform.right;
                Vector2 endPoint = startPoint + 0.5f * segmentLength * direction;
                segmentPos = endPoint;
            }

            GameObject seg = new GameObject("RopeSegment_" + segments.Length);
            seg.layer = LayerMask.NameToLayer("Rope");
            seg.transform.position = segmentPos;
            seg.transform.LookAt(connectorObject.transform.position + connectorObject.transform.forward, connectorObject.transform.up);
            //seg.transform.rotation = connectorObject.transform.rotation;

            var rb = seg.AddComponent<Rigidbody2D>();
            rb.mass = segmentMass;
            rb.gravityScale = 1f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            BoxCollider2D box = seg.AddComponent<BoxCollider2D>();
            box.size = new Vector2(segmentLength, ropeWidth);
            box.isTrigger = true;

            HingeJoint2D newHinge = seg.AddComponent<HingeJoint2D>();
            newHinge.useConnectedAnchor = true;
            Vector2 anchorPos = new Vector2(segmentLength * -0.5f, 0f);
            newHinge.anchor = anchorPos;

            if (segments.Length == 0)
                newHinge.autoConfigureConnectedAnchor = false;
            else
                newHinge.autoConfigureConnectedAnchor = true;

            newHinge.connectedAnchor = Vector2.zero;

            if (segments.Length > 0)
            {
                newHinge.connectedAnchor += direction * connectorObject.GetComponent<Collider2D>().bounds.extents.x;

                // Need to connect last segment to new segment
                HingeJoint2D lastSegment = segments[segments.Length - 1];
                Rigidbody2D lastSegmentRB = lastSegment.GetComponent<Rigidbody2D>();
                newHinge.connectedBody = lastSegmentRB;

                if (createDistanceJoints)
                {
                    var dist = seg.AddComponent<DistanceJoint2D>();
                    dist.autoConfigureDistance = false;
                    dist.connectedBody = lastSegmentRB;
                    dist.distance = jointDistanceRatio * segmentLength;
                    dist.maxDistanceOnly = false;
                }
            }
            else
            {
                // First segment, connect to firstConnector if leader is set
                if (leader != null)
                {
                    newHinge.connectedBody = leader.GetComponent<Rigidbody2D>();
                }
                else
                {
                    // Cannot constraint to anything as no leader attached
                    newHinge.useConnectedAnchor = false;
                }

                // Also attach rope collider to attach leader if any
                ropeAnchor.GetComponent<Collider2D>().enabled = true;
                ropeAnchor.transform.SetParent(newHinge.transform);
                ropeAnchor.transform.localPosition = Vector3.zero;
                ropeAnchor.transform.localScale = new Vector3(segmentLength, ropeWidth, 1f);
            }


            // Finally connect lastConnector game Object to the new segment
            HingeJoint2D lastConnectorHinge = belayer.GetComponent<HingeJoint2D>();
            lastConnectorHinge.connectedBody = newHinge.GetComponent<Rigidbody2D>();
            lastConnectorHinge.useConnectedAnchor = true;

            lastConnectorHinge.anchor = Vector2.zero;

            lastConnectorHinge.autoConfigureConnectedAnchor = false;
            lastConnectorHinge.connectedAnchor = new Vector2(segmentLength * 0.5f, 0f);

            // Store new segment
            segments = segments.Append(newHinge).ToArray();

            // Increase global joint distance
            if (jointBetweenConnectors != null)
                jointBetweenConnectors.distance = segmentLength * segments.Length;
        }
    }*/
    
    private void ConnectDistanceJointFromBelayerToLeader(bool connect)
    {
        if (connect)
        {
            Assert.IsNull(jointBetweenConnectors, "Belayer cannot be null when connecting DistanceJoint2D to leader");
            jointBetweenConnectors = belayer.AddComponent<DistanceJoint2D>();
            jointBetweenConnectors.autoConfigureDistance = false;
            jointBetweenConnectors.connectedBody = Leader.GetComponent<Rigidbody2D>();
            jointBetweenConnectors.maxDistanceOnly = true;
            jointBetweenConnectors.distance = segmentLength * segments.Length;
        }
        else
        {
            // Destroy firstConnector Distance2D joint to lastConnector
            DistanceJoint2D firstConnectorDistance = belayer.GetComponent<DistanceJoint2D>();
            DestroyImmediate(firstConnectorDistance);
        }
    }

    public int getSegmentCount()
    {
        return segments.Length;
    }

    public int DecreaseRope(GameObject requester)
    {
        // Remove last segment
        if (segments.Length == 0)
        {
            return 0;
        }

        if (requester != belayer)
        {
            Debug.Log("Cannot increase rope as requester " + requester.name + " is not the belayer");
            return segments.Length;
        }

        // Reconnect lastConnector to previous segment or firstConnector
        HingeJoint2D lastConnectorHinge = belayer.GetComponent<HingeJoint2D>();
        if (segments.Length > 1)
        {
            HingeJoint2D previousSegment = segments[segments.Length - 2];
            Vector2 direction = previousSegment.transform.right;
            lastConnectorHinge.connectedBody = previousSegment.GetComponent<Rigidbody2D>();
            lastConnectorHinge.useConnectedAnchor = true;

            lastConnectorHinge.anchor = Vector2.zero;
            lastConnectorHinge.anchor -= (Vector2)belayer.transform.right * belayer.GetComponent<Collider2D>().bounds.extents.x;

            Vector2 anchorPos = new Vector2(segmentLength * -0.5f, 0f);
            lastConnectorHinge.anchor = anchorPos;
            lastConnectorHinge.autoConfigureConnectedAnchor = false;
            lastConnectorHinge.connectedAnchor = Vector2.zero;
            lastConnectorHinge.connectedAnchor += direction * segmentLength * 0.5f;
        }
        else
        {
            //lastConnectorHinge.connectedBody = null; // Seems to bug if we call that, need to let an invalide reference ...
            lastConnectorHinge.anchor = Vector2.zero;
            lastConnectorHinge.autoConfigureConnectedAnchor = true;
            // Remove global joint
            DestroyImmediate(jointBetweenConnectors);
            jointBetweenConnectors = null;

            // Destroy firstConnector Distance2D joint to lastConnector
            ConnectDistanceJointFromBelayerToLeader(false);

            // Reconnect rope anchor to rope
            ropeAnchor.transform.SetParent(gameObject.transform);
            ropeAnchor.GetComponent<Collider2D>().enabled = false;

            // Reinit leader & belayer references
            Leader = null;
            belayer = null;
        }

        HingeJoint2D lastSegment = segments[segments.Length - 1];
        DestroyImmediate(lastSegment.gameObject);
        segments = segments.Take(segments.Length - 1).ToArray();

        if (jointBetweenConnectors != null)
        {
            // Decrease global joint distance
            jointBetweenConnectors.distance = segmentLength * segments.Length;
        }

        return segments.Length;
    }

    public void DestroyRope()
    {
        while (segments.Length > 0)
        {
            DecreaseRope(belayer);
        }
    }

    public float getCurrentRopeLength()
    {
        return segments.Length * segmentLength;
    }

    public float GetNbSegments()
    {
        return segments.Length;
    }

    public float GetSegmentMass()
    {
        return segmentMass;
    }

    public bool IsRopeTensed()
    {
        // Rope is considered tensed if the distance between both connectors is close to the rope length & height difference between both connectors is significative
        if (segments.Length == 0 || Leader == null)
            return false;

        float distance = Vector2.Distance(Leader.transform.position, belayer.transform.position);
        float ropeLength = segments.Length * segmentLength;
        bool isRopeTensed = Mathf.Abs(distance - ropeLength) < maxDifForRopeTension;
        return isRopeTensed;
    }

    public bool AttachLeader(GameObject gameObject)
    {
        if (Leader != null)
        {
            Debug.LogError("Cannot attach leader as there is already a leader attached to the rope");
            return false;
        }

        // Get first segment & attach to it
        if (segments.Length > 0)
        {
            Leader = gameObject;
            ConnectDistanceJointFromBelayerToLeader(true);
            HingeJoint2D firstSegment = segments[0];
            firstSegment.useConnectedAnchor = true;
            firstSegment.connectedBody = gameObject.GetComponent<Rigidbody2D>();
            Vector2 direction = gameObject.transform.right;
            Vector2 segmentPos = (Vector2)Leader.transform.position + 0.5f * segmentLength * direction;
            firstSegment.transform.position = segmentPos;

        }
        else
        {
            Debug.LogError("Cannot attach leader as there is no rope segment created yet");
            return false;
        }

        return true;
    }
}
