using UnityEngine;

namespace PeakTrainer
{
    /// <summary>Composant persistant qui fait tourner le trainer.</summary>
    internal class TrainerCore : MonoBehaviour
    {
        private float _nextSave;

        private void Update()
        {
            Hotkeys.Update();
            Menu.UpdateClickBlock();
            Features.Tick();
            Esp.Scan();
            Hud.Tick();

            if (Time.unscaledTime > _nextSave)
            {
                _nextSave = Time.unscaledTime + 3f;
                Cfg.SaveIfDirty();
            }
        }

        private void LateUpdate() => Features.LateTick();

        private void FixedUpdate() => Features.FixedTick();

        private void OnGUI()
        {
            Theme.Init();
            float scale = Menu.Scale;
            Esp.Draw(scale);

            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            Hud.DrawWatermark(scale);
            Hud.Draw(scale);
            Toast.Draw(scale);
            GUI.matrix = old;

            Menu.Draw();
        }

        private void OnApplicationQuit() => Cfg.SaveIfDirty();
    }
}
