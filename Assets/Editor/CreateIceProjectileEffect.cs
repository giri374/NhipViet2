using System.IO;
using UnityEditor;
using UnityEngine;

public static class CreateIceProjectileEffect
{
    public static void Execute()
    {
        Directory.CreateDirectory("Assets/VFX/IceProjectile");

        Texture2D softCircle = CreateSoftCircleTexture(256);
        Texture2D streak = CreateStreakTexture(256, 64);
        Texture2D shard = CreateShardTexture(128);

        SaveTexture(softCircle, "Assets/VFX/IceProjectile/IceSoftCircle.png");
        SaveTexture(streak, "Assets/VFX/IceProjectile/IceStreak.png");
        SaveTexture(shard, "Assets/VFX/IceProjectile/IceShard.png");
        AssetDatabase.Refresh();

        Material glowMat = CreateParticleMaterial("Assets/VFX/IceProjectile/IceGlow.mat", "Assets/VFX/IceProjectile/IceSoftCircle.png", "Mobile/Particles/Additive", new Color(0.45f, 0.9f, 1f, 0.85f));
        Material trailMat = CreateParticleMaterial("Assets/VFX/IceProjectile/IceTrail.mat", "Assets/VFX/IceProjectile/IceStreak.png", "Mobile/Particles/Additive", new Color(0.25f, 0.8f, 1f, 0.7f));
        Material shardMat = CreateParticleMaterial("Assets/VFX/IceProjectile/IceShardParticles.mat", "Assets/VFX/IceProjectile/IceShard.png", "Mobile/Particles/Alpha Blended", new Color(0.75f, 0.95f, 1f, 0.9f));

        Material coreMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        coreMat.name = "IceProjectileCore";
        coreMat.SetColor("_BaseColor", new Color(0.45f, 0.9f, 1f, 0.62f));
        coreMat.SetColor("_EmissionColor", new Color(0.0f, 0.85f, 1f, 1f) * 2.2f);
        coreMat.EnableKeyword("_EMISSION");
        coreMat.SetFloat("_Smoothness", 0.85f);
        AssetDatabase.CreateAsset(coreMat, "Assets/VFX/IceProjectile/IceProjectileCore.mat");

        GameObject existing = GameObject.Find("Ice Projectile Effect");
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        GameObject root = new GameObject("Ice Projectile Effect");
        root.transform.position = new Vector3(-2.5f, 1.35f, 0f);
        root.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
        root.AddComponent<IceProjectilePreview>();

        ParticleSystem main = root.AddComponent<ParticleSystem>();
        ConfigureCoreGlow(main, glowMat);

        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        core.name = "Faceted Ice Spear Core";
        core.transform.SetParent(root.transform, false);
        core.transform.localPosition = Vector3.zero;
        core.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        core.transform.localScale = new Vector3(0.28f, 0.95f, 0.28f);
        core.GetComponent<Renderer>().sharedMaterial = coreMat;
        Object.DestroyImmediate(core.GetComponent<Collider>());

        GameObject trail = new GameObject("Frosty Additive Trail");
        trail.transform.SetParent(root.transform, false);
        trail.transform.localPosition = new Vector3(0f, -0.55f, 0f);
        ParticleSystem trailPs = trail.AddComponent<ParticleSystem>();
        ConfigureTrail(trailPs, trailMat);

        GameObject shards = new GameObject("Orbiting Ice Shards");
        shards.transform.SetParent(root.transform, false);
        ParticleSystem shardPs = shards.AddComponent<ParticleSystem>();
        ConfigureShards(shardPs, shardMat);

        GameObject mist = new GameObject("Cold Mist Wake");
        mist.transform.SetParent(root.transform, false);
        mist.transform.localPosition = new Vector3(0f, -0.35f, 0f);
        ParticleSystem mistPs = mist.AddComponent<ParticleSystem>();
        ConfigureMist(mistPs, glowMat);

        Selection.activeGameObject = root;
        EditorUtility.SetDirty(root);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
    }

    private static Material CreateParticleMaterial(string path, string texturePath, string shaderName, Color tint)
    {
        Material mat = new Material(Shader.Find(shaderName));
        mat.name = Path.GetFileNameWithoutExtension(path);
        mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        mat.SetColor("_TintColor", tint);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static void ConfigureCoreGlow(ParticleSystem ps, Material mat)
    {
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 0.28f;
        main.startSpeed = 0.18f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.2f, 0.95f, 1f, 0.35f), new Color(0.85f, 1f, 1f, 0.8f));
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 80;

        var emission = ps.emission;
        emission.rateOverTime = 36f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.16f;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingOrder = 2;
    }

    private static void ConfigureTrail(ParticleSystem ps, Material mat)
    {
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.34f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.1f, 0.75f, 1f, 0.65f), new Color(0.8f, 1f, 1f, 0.25f));
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 180;

        var emission = ps.emission;
        emission.rateOverTime = 95f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 10f;
        shape.radius = 0.12f;
        shape.rotation = new Vector3(180f, 0f, 0f);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        size.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 2.6f;
        renderer.velocityScale = 0.4f;
        renderer.sortingOrder = 1;
    }

    private static void ConfigureShards(ParticleSystem ps, Material mat)
    {
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.95f, 1f, 0.85f), new Color(0.15f, 0.75f, 1f, 0.55f));
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 70;

        var emission = ps.emission;
        emission.rateOverTime = 18f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.32f;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingOrder = 3;
    }

    private static void ConfigureMist(ParticleSystem ps, Material mat)
    {
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.85f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.65f, 0.95f, 1f, 0.18f), new Color(1f, 1f, 1f, 0.08f));
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 60;

        var emission = ps.emission;
        emission.rateOverTime = 25f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 25f;
        shape.radius = 0.22f;
        shape.rotation = new Vector3(180f, 0f, 0f);

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingOrder = 0;
    }

    private static Texture2D CreateSoftCircleTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center) / (size / 2f);
                float a = Mathf.Clamp01(1f - d);
                a = Mathf.Pow(a, 2.2f);
                tex.SetPixel(x, y, new Color(0.75f, 0.97f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateStreakTexture(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(width * 0.82f, height / 2f);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float lengthFade = Mathf.Clamp01((float)x / width);
                float vertical = 1f - Mathf.Abs(y - center.y) / (height / 2f);
                float a = Mathf.Pow(Mathf.Clamp01(vertical), 2.8f) * Mathf.Pow(lengthFade, 1.5f);
                tex.SetPixel(x, y, new Color(0.55f, 0.9f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateShardTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 a = new Vector2(size * 0.5f, size * 0.95f);
        Vector2 b = new Vector2(size * 0.18f, size * 0.18f);
        Vector2 c = new Vector2(size * 0.82f, size * 0.18f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y);
                bool inside = PointInTriangle(p, a, b, c);
                float edge = inside ? Mathf.Clamp01(1f - Mathf.Abs(x - size * 0.5f) / (size * 0.42f)) : 0f;
                tex.SetPixel(x, y, new Color(0.82f, 0.98f, 1f, inside ? Mathf.Lerp(0.45f, 1f, edge) : 0f));
            }
        }
        tex.Apply();
        return tex;
    }

    private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float s = a.y * c.x - a.x * c.y + (c.y - a.y) * p.x + (a.x - c.x) * p.y;
        float t = a.x * b.y - a.y * b.x + (a.y - b.y) * p.x + (b.x - a.x) * p.y;
        if ((s < 0) != (t < 0)) return false;
        float area = -b.y * c.x + a.y * (c.x - b.x) + a.x * (b.y - c.y) + b.x * c.y;
        return area < 0 ? (s <= 0 && s + t >= area) : (s >= 0 && s + t <= area);
    }

    private static void SaveTexture(Texture2D texture, string path)
    {
        File.WriteAllBytes(path, texture.EncodeToPNG());
    }
}
