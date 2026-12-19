using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Explicit Editor actions: never run on import and never alter the gameplay scene during checks.
public static class WildRootPolishChecks
{
    [MenuItem("Tools/WildRoot/Apply Movement Polish")]
    public static void ApplyMovementPolish()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Leave Play Mode before configuring movement.");
        PlayerMovement player = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>();
        if (player == null) throw new InvalidOperationException("Open SampleScene first.");
        var collider = player.GetComponent<BoxCollider2D>();
        var rigidbody = player.GetComponent<Rigidbody2D>();
        if (collider == null || rigidbody == null) throw new InvalidOperationException("Expected existing player physics components.");
        if (!AssetDatabase.IsValidFolder("Assets/Physics")) AssetDatabase.CreateFolder("Assets", "Physics");
        const string path = "Assets/Physics/PlayerMovement.physicsMaterial2D";
        var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (material == null) { material = new PhysicsMaterial2D("PlayerMovement"); AssetDatabase.CreateAsset(material, path); }
        material.friction = 0f; material.bounciness = 0f;
        EditorUtility.SetDirty(material);
        Undo.RecordObjects(new UnityEngine.Object[] { collider, rigidbody }, "Tune player feet collider");
        collider.size = new Vector2(0.48f, 0.28f);
        collider.offset = new Vector2(0f, -0.28f);
        collider.edgeRadius = 0.04f;
        collider.sharedMaterial = material;
        rigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;
        rigidbody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(player.gameObject.scene);
        Debug.Log("WildRoot: saved feet collider (0.48 x 0.28, offset -0.28), frictionless movement and continuous collision detection.");
    }

    [MenuItem("Tools/WildRoot/Run Construction Physics Checks")]
    public static void RunPhysicsChecks()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Run isolated physics checks outside Play Mode.");
        Scene previous = SceneManager.GetActiveScene();
        Scene testScene = SceneManager.CreateScene("WildRoot isolated physics checks", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
        var checks = new List<string>();
        try
        {
            SceneManager.SetActiveScene(testScene);
            var grid = new GameObject("Test grid").AddComponent<WorldGrid>();
            var doorItem = AssetDatabase.LoadAssetAtPath<ConstructionItem>("Assets/Data/Construction/WoodenDoor.asset");
            var gateItem = AssetDatabase.LoadAssetAtPath<ConstructionItem>("Assets/Data/Construction/WoodenGate.asset");
            if (doorItem == null || gateItem == null) throw new InvalidOperationException("Door/gate assets missing.");
            foreach (var item in new[] { doorItem, gateItem })
                foreach (bool vertical in new[] { false, true })
                    CheckDoor(testScene, grid, item, vertical, checks);
            Directory.CreateDirectory("Temp");
            File.WriteAllLines("Temp/ConstructionPhysicsChecks.txt", checks);
            Debug.Log($"WildRoot Unity physics checks PASS ({checks.Count} checks). Report: Temp/ConstructionPhysicsChecks.txt");
        }
        catch (Exception exception)
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/ConstructionPhysicsChecks.txt", "FAIL\n" + exception);
            Debug.LogException(exception);
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(testScene, true);
        }
    }

    private static void CheckDoor(Scene scene, WorldGrid grid, ConstructionItem item, bool vertical, List<string> checks)
    {
        var root = new GameObject("Check fixture");
        var doorObject = (GameObject)PrefabUtility.InstantiatePrefab(item.structurePrefab, scene);
        doorObject.transform.SetParent(root.transform);
        doorObject.transform.position = Vector3.zero;
        var placed = doorObject.AddComponent<PlacedConstruction>();
        grid.ConstructionCells.TryOccupy(0, 0, ConstructionLayer.Structure);
        placed.Initialize(grid, Vector2Int.zero, ConstructionLayer.Structure);
        placed.ConfirmPlacement(item, vertical);
        var door = doorObject.GetComponent<BoxCollider2D>();
        // A closed leaf retains its shape while becoming a trigger when opened.
        grid.ConstructionCells.SetOpen(0, 0, true);
        var hits = new List<Collider2D>();
        string label = item.itemName + (vertical ? " vertical: " : " horizontal: ");
        void Require(bool condition, string message)
        { if (!condition) throw new Exception(label + message); checks.Add("PASS " + label + message); }

        var actor = new GameObject("Actor feet"); actor.transform.SetParent(root.transform);
        var actorBody = actor.AddComponent<Rigidbody2D>(); actorBody.gravityScale = 0;
        actorBody.constraints = RigidbodyConstraints2D.FreezeRotation;
        actorBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var feet = actor.AddComponent<BoxCollider2D>(); feet.size = new Vector2(0.48f, 0.28f);
        feet.offset = new Vector2(0, -0.28f); feet.edgeRadius = 0.04f;
        feet.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics/PlayerMovement.physicsMaterial2D");
        actorBody.position = new Vector2(4, 4);
        Require(!ConstructionObstruction.IsBlocked(door, hits), "clear doorway ignores self");
        actorBody.position = (Vector2)door.bounds.center - feet.offset;
        Require(ConstructionObstruction.IsBlocked(door, hits), "actor in closed leaf blocks closure");
        actorBody.position = new Vector2(4, 4);
        var sensorObject = new GameObject("Pickup sensor"); sensorObject.transform.SetParent(root.transform);
        var sensor = sensorObject.AddComponent<BoxCollider2D>(); sensor.size = Vector2.one * 2; sensor.isTrigger = true;
        Require(!ConstructionObstruction.IsBlocked(door, hits), "overlapping trigger sensor does not obstruct");
        sensor.enabled = false;
        for (int side = -1; side <= 1; side += 2)
        {
            var neighbor = new GameObject("Adjacent wall"); neighbor.transform.SetParent(root.transform);
            neighbor.transform.position = vertical ? new Vector3(0, side, 0) : new Vector3(side, 0, 0);
            neighbor.AddComponent<BoxCollider2D>().size = Vector2.one;
        }
        Require(!ConstructionObstruction.IsBlocked(door, hits), "adjacent walls do not obstruct");
        actorBody.position = vertical ? new Vector2(-1.5f, 0.28f) : new Vector2(0, -1.5f);
        var physics = scene.GetPhysicsScene2D();
        for (int step = 0; step < 60; step++)
        { actorBody.linearVelocity = vertical ? Vector2.right * 3 : Vector2.up * 3; physics.Simulate(0.02f); }
        Require((vertical ? actorBody.position.x : actorBody.position.y) > 1f, "feet pass through open one-cell doorway");
        grid.ConstructionCells.SetOpen(0, 0, false);
        actorBody.position = vertical ? new Vector2(-1.5f, 0.28f) : new Vector2(0, -1.5f);
        for (int step = 0; step < 60; step++)
        { actorBody.linearVelocity = vertical ? Vector2.right * 3 : Vector2.up * 3; physics.Simulate(0.02f); }
        Require((vertical ? actorBody.position.x : actorBody.position.y) < 0.2f, "closed leaf remains a solid boundary");
        UnityEngine.Object.DestroyImmediate(root);
    }
}
