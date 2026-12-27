using Comfort.Common;
using EFT;
using UnityEngine;

namespace AutoIFF.Codebase
{
    public class LocalPlayerWatcher : MonoBehaviour
    {
        private GameWorld raidWorld;
        private Player attachedTo;
#if SPT50

        public LocalPlayerWatcher(System.IntPtr pointer) : base(pointer) { }
#endif
        public void Begin(GameWorld world)
        {
            raidWorld = world;
            attachedTo = null;
            enabled = true;
        }
        public void Track(Player player)
        {
            attachedTo = player;
        }
        public void Stop()
        {
            raidWorld = null;
            attachedTo = null;
            enabled = false;
        }

        private void Update()
        {
            var gameWorld = Singleton<GameWorld>.Instantiated ? Singleton<GameWorld>.Instance : null;
            if (raidWorld == null || !GameObjects.Same(gameWorld, raidWorld))
            {
                Stop();
                return;
            }
            var mainPlayer = raidWorld.MainPlayer;
            if (mainPlayer == null)
            {
                attachedTo = null;
                return;
            }
            if (GameObjects.Same(mainPlayer, attachedTo))
                return;
            if (attachedTo != null)
            {
                var stale = attachedTo.GetComponent<IdentifierManager>();
                if (stale != null)
                    Destroy(stale);
            }

            attachedTo = mainPlayer;
            AutoIffActivation.ActivateFor(mainPlayer, "local player changed — reactivating after respawn");
        }
    }
}
