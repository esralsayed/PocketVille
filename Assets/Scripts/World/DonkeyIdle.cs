using UnityEngine;

/// <summary>Adds a simple idle rig to the static, loaded donkey model.</summary>
public class DonkeyIdle : MonoBehaviour
{
    // The imported mesh faces local +X and stands with local -Z up.
    static readonly Vector3 HeadPivot = new Vector3(0.21f, 0f, -0.15f);
    static readonly Vector3 TorsoPivot = new Vector3(0f, 0f, -0.055f);

    Transform head;
    Transform torso;
    float phase;

    public static Mesh CreateIdleMesh(Mesh source)
    {
        if (!source.isReadable) return null;

        Mesh mesh = Instantiate(source);
        mesh.name = source.name + " Idle";
        mesh.bindposes = new[]
        {
            Matrix4x4.identity, Matrix4x4.Translate(-HeadPivot), Matrix4x4.Translate(-TorsoPivot)
        };
        Vector3[] vertices = mesh.vertices;
        var weights = new BoneWeight[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 vertex = vertices[i];
            float headWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 0.39f, vertex.x))
                * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, -0.09f, vertex.z));
            float torsoWeight = (1f - headWeight) * 0.7f
                * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, -0.14f, vertex.z));
            var body = (index: 0, weight: 1f - headWeight - torsoWeight);
            var neck = (index: 1, weight: headWeight);
            var chest = (index: 2, weight: torsoWeight);
            if (body.weight < neck.weight) (body, neck) = (neck, body);
            if (neck.weight < chest.weight) (neck, chest) = (chest, neck);
            if (body.weight < neck.weight) (body, neck) = (neck, body);
            weights[i] = new BoneWeight
            {
                boneIndex0 = body.index,
                weight0 = body.weight,
                boneIndex1 = neck.index,
                weight1 = neck.weight,
                boneIndex2 = chest.index,
                weight2 = chest.weight
            };
        }
        mesh.boneWeights = weights;
        return mesh;
    }

    public void Initialize(Mesh idleMesh, float phaseOffset)
    {
        phase = phaseOffset;
        head = CreateBone("Head", HeadPivot);
        torso = CreateBone("Torso", TorsoPivot);
        MeshRenderer original = GetComponent<MeshRenderer>();
        var visual = new GameObject("Animated Donkey");
        visual.transform.SetParent(transform, false);
        var skin = visual.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh = idleMesh;
        skin.sharedMaterials = original.sharedMaterials;
        skin.rootBone = transform;
        skin.bones = new[] { transform, head, torso };
        skin.quality = SkinQuality.Bone4;
        Bounds bounds = idleMesh.bounds;
        bounds.Expand(0.15f);
        skin.localBounds = bounds;
        original.enabled = false;
    }

    Transform CreateBone(string label, Vector3 position)
    {
        Transform bone = new GameObject(label).transform;
        bone.SetParent(transform, false);
        bone.localPosition = position;
        return bone;
    }

    void Update()
    {
        float t = Time.time + phase;
        torso.localPosition = TorsoPivot + Vector3.back * (0.006f * Mathf.Sin(t * 2.1f));
        float dip = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.85f)), 6f);
        head.localRotation = Quaternion.AngleAxis(-3f * Mathf.Sin(t * 1.7f) - 12f * dip, Vector3.up)
            * Quaternion.AngleAxis(8f * Mathf.Sin(t * 0.95f), Vector3.back);
    }
}
