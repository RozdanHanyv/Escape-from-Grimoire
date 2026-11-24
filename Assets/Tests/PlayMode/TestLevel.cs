using NUnit.Framework;
using System.Collections;
using UnityEngine;

// A small level that the play mode tests build from code. A block at (x, y, z) fills the unit cube from (x, y, z) to (x+1, y+1, z+1),
// and its collider is on the World3D layer like a painted block. The player is built like the Player prefab.
sealed class TestLevel
{
    public GameObject Root { get; } = new GameObject("TestLevel");
    public DimensionManager Manager { get; private set; }
    public PlayerController Player { get; private set; }
    public FlatColliderBuilder Builder { get; private set; }

    public void Block(int x, int y, int z = 0)
    {
        var block = new GameObject($"Block_{x}_{y}_{z}") { layer = LayerMask.NameToLayer("World3D") };
        block.transform.SetParent(Root.transform, false);
        block.transform.position = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f);
        block.AddComponent<BoxCollider>();
    }

    public void Floor(int fromX, int toX)
    {
        for (int x = fromX; x <= toX; x++) Block(x, 0);
    }

    public void Column(int x, int fromY, int toY, int z = 0)
    {
        for (int y = fromY; y <= toY; y++) Block(x, y, z);
    }

    // The blocks must exist before this call, because FlatColliderBuilder builds the 2D colliders in Awake.
    public void Start(Vector3 playerPosition)
    {
        Builder = Root.AddComponent<FlatColliderBuilder>();
        Manager = new GameObject("DimensionManager").AddComponent<DimensionManager>();

        var playerObject = new GameObject("Player") { layer = LayerMask.NameToLayer("Player") };
        playerObject.transform.position = playerPosition;
        var controller = playerObject.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.35f;
        controller.center = new Vector3(0f, 1f, 0f);
        controller.stepOffset = 0.1f;
        controller.skinWidth = 0.02f;
        Player = playerObject.AddComponent<PlayerController>();
        Player.useDebugInput = true;
    }

    public void Destroy()
    {
        if (Player != null) Object.DestroyImmediate(Player.gameObject);
        if (Manager != null) Object.DestroyImmediate(Manager.gameObject);
        Object.DestroyImmediate(Root);
    }

    public IEnumerator WaitForGround(float timeout = 2f)
    {
        float waited = 0f;
        while (!Player.IsGrounded && waited < timeout)
        {
            waited += Time.deltaTime;
            yield return null;
        }
        Assert.IsTrue(Player.IsGrounded, "The player did not land on the floor.");
    }

    // The switch blends with unscaled time, so wait with unscaled time as well.
    public static IEnumerator WaitForTransition(float timeout = 2f)
    {
        float waited = 0f;
        while (DimensionManager.IsTransitioning && waited < timeout)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }
        Assert.IsFalse(DimensionManager.IsTransitioning, "The transition did not finish.");
    }
}
