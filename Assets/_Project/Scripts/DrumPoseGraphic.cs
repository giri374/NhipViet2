using UnityEngine;
using UnityEngine.UI;
using Joint = PoseJointProvider.Joint;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class DrumPoseGraphic : MaskableGraphic
{
    [SerializeField] private PoseJointProvider pose;
    [SerializeField] private Color leftColor = new Color32(44, 222, 255, 255);
    [SerializeField] private Color rightColor = new Color32(255, 103, 156, 255);

    protected override void OnEnable()
    {
        base.OnEnable();
        if (pose != null)
            pose.PoseUpdated += SetVerticesDirty;
    }

    protected override void OnDisable()
    {
        if (pose != null)
            pose.PoseUpdated -= SetVerticesDirty;
        base.OnDisable();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (pose == null || !pose.HasPose)
            return;

        Rect area = GetPixelAdjustedRect();
        float width = area.width * 0.004f;
        bool leftVisible = TryPoint(Joint.LeftShoulder, area, out Vector2 left);
        bool rightVisible = TryPoint(Joint.RightShoulder, area, out Vector2 right);
        if (leftVisible && rightVisible)
            Line(mesh, left, right, width);

        if (leftVisible)
            Arm(mesh, area, left, Joint.LeftElbow, Joint.LeftWrist, width, leftColor);
        if (rightVisible)
            Arm(mesh, area, right, Joint.RightElbow, Joint.RightWrist, width, rightColor);
    }

    private bool TryPoint(Joint joint, Rect area, out Vector2 point)
    {
        point = default;
        if (!pose.TryGetImageJoint(joint, out PoseJointProvider.JointSample sample) ||
            sample.Visibility.GetValueOrDefault(1) < 0.5f || sample.Presence.GetValueOrDefault(1) < 0.5f)
            return false;

        Vector3 position = sample.Position;
        if (!new Rect(0.015f, 0.015f, 0.97f, 0.97f).Contains(position))
            return false;

        point = new Vector2(area.xMin + position.x * area.width, area.yMax - position.y * area.height);
        return true;
    }

    private void Arm(VertexHelper mesh, Rect area, Vector2 shoulder, Joint elbowJoint, Joint wristJoint,
        float width, Color tint)
    {
        bool showElbow = TryPoint(elbowJoint, area, out Vector2 elbow);
        bool showWrist = TryPoint(wristJoint, area, out Vector2 wrist);
        if (showElbow)
            Line(mesh, shoulder, elbow, width);
        if (showElbow && showWrist)
            Line(mesh, elbow, wrist, width);

        Dot(mesh, shoulder, width * 2.5f, tint);
        if (showElbow)
            Dot(mesh, elbow, width * 1.8f, tint);
        if (showWrist)
            Dot(mesh, wrist, width * 2.5f, tint);
    }

    private void Line(VertexHelper mesh, Vector2 start, Vector2 end, float width)
    {
        Vector2 normal = Vector2.Perpendicular(end - start).normalized * width;
        Quad(mesh, start - normal, start + normal, end + normal, end - normal, color);
    }

    private static void Dot(VertexHelper mesh, Vector2 point, float radius, Color tint)
    {
        Quad(mesh, point + Vector2.up * radius, point + Vector2.right * radius,
            point - Vector2.up * radius, point - Vector2.right * radius, tint);
    }

    private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
    {
        int index = mesh.currentVertCount;
        mesh.AddVert(a, tint, Vector2.zero);
        mesh.AddVert(b, tint, Vector2.zero);
        mesh.AddVert(c, tint, Vector2.zero);
        mesh.AddVert(d, tint, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index + 2, index + 3, index);
    }
}

