using UnityEngine;

namespace Game.Movement
{
    /// <summary>
    /// Tunable inputs for a single collision probe. Distances are EXTRA length added
    /// on top of the collider's extents, matching the original hand-rolled controllers.
    /// </summary>
    public struct CollisionSettings
    {
        public int groundRayCount;     // 1 = single center ray (enemy), 3 = center/left/right (player)
        public float groundWidthRatio; // 3-ray mode: side ray X offset = extents.x * ratio
        public float groundDistance;   // extra downward length beyond extents.y
        public float wallDistance;     // extra sideways length beyond extents.x
        public float wallOffsetRatio;  // dual wall rays at +/- extents.y * ratio
        public bool wallRequireBoth;   // true = AND (player), false = OR (enemy)
        public bool enableHead;        // upward head ray (player only)
        public bool enableLedge;       // forward-down ledge ray (enemy only)
        public Vector2 ledgeOffset;    // ledge ray origin offset from center (x scaled by facing)
        public float ledgeDistance;    // ledge ray downward length
    }

    /// <summary>
    /// Result of one collision probe. Pure data; callers decide what to do with it
    /// (events, coyote time, velocity clamping, AI turning, ...).
    /// </summary>
    public struct CollisionState
    {
        public bool grounded;
        public bool touchingWall;
        public bool headHit;
        public bool ledgeDetected;
    }

    /// <summary>
    /// Shared raycast boilerplate used by BOTH PlayerController and PhysicCore so the
    /// ground / wall / ledge / head probing logic lives in one place. Movement feel and
    /// state handling stay in each controller. Plain C# class (not a MonoBehaviour) so it
    /// is cheap to construct and easy to test.
    /// </summary>
    public class CollisionChecker2D
    {
        private readonly Collider2D _col;
        private readonly LayerMask _layer;

        // Mutable so callers can refresh distance values from their own config each frame.
        public CollisionSettings Settings;

        public CollisionChecker2D(Collider2D col, LayerMask layer, CollisionSettings settings)
        {
            _col = col;
            _layer = layer;
            Settings = settings;
        }

        public CollisionState Probe(int facingDirection)
        {
            Physics2D.queriesStartInColliders = false;

            Vector2 center = _col.bounds.center;
            Vector2 extents = _col.bounds.extents;
            float groundDist = extents.y + Settings.groundDistance;
            float wallDist = extents.x + Settings.wallDistance;
            Vector2 sideDir = Vector2.right * facingDirection;

            CollisionState state = default;

            // --- Ground ---
            if (Settings.groundRayCount >= 3)
            {
                float width = extents.x * Settings.groundWidthRatio;
                state.grounded =
                    Physics2D.Raycast(center, Vector2.down, groundDist, _layer) ||
                    Physics2D.Raycast(center - new Vector2(width, 0), Vector2.down, groundDist, _layer) ||
                    Physics2D.Raycast(center + new Vector2(width, 0), Vector2.down, groundDist, _layer);
            }
            else
            {
                state.grounded = Physics2D.Raycast(center, Vector2.down, groundDist, _layer);
            }

            // --- Wall (dual ray: shoulder + knee) ---
            float wallOffsetY = extents.y * Settings.wallOffsetRatio;
            bool wallTop = Physics2D.Raycast(center + new Vector2(0, wallOffsetY), sideDir, wallDist, _layer);
            bool wallBot = Physics2D.Raycast(center - new Vector2(0, wallOffsetY), sideDir, wallDist, _layer);
            state.touchingWall = Settings.wallRequireBoth ? (wallTop && wallBot) : (wallTop || wallBot);

            // --- Head ---
            if (Settings.enableHead)
                state.headHit = Physics2D.Raycast(center, Vector2.up, groundDist, _layer);

            // --- Ledge (true = no ground ahead, i.e. an edge) ---
            if (Settings.enableLedge)
            {
                Vector2 ledgeOrigin = center + new Vector2(Settings.ledgeOffset.x * facingDirection, 0);
                state.ledgeDetected = Physics2D.Raycast(ledgeOrigin, Vector2.down, Settings.ledgeDistance, _layer).collider == null;
            }

            return state;
        }
    }
}
