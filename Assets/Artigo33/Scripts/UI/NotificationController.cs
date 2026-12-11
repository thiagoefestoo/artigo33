using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Artigo33
{
    public sealed class NotificationController
    {
        public bool Busy { get; private set; }
        public string Message { get; private set; }

        public async Task Run(Func<Task> action, Action onExpired = null)
        {
            if (Busy) return;
            Busy = true;
            Message = null;
            try { await action(); }
            catch (ApiException error) when (error.Status == 401 && onExpired != null) { onExpired(); }
            catch (Exception error) { Message = error.Message; }
            finally { Busy = false; }
        }

        public void Draw()
        {
            if (Busy) GUILayout.Label("Carregando…");
            else if (!string.IsNullOrEmpty(Message)) GUILayout.Label(Message);
        }
    }

    public abstract class GameScreen : MonoBehaviour
    {
        protected readonly NotificationController Notice = new();
        protected GameManager Game => GameManager.Instance;

        protected void Expired()
        {
            Game.Characters.Clear();
            SceneLoader.Open(SceneLoader.Login);
        }

        protected void DrawPanel(string title, Action content)
        {
            var width = Mathf.Min(420, Screen.width - 32);
            GUILayout.BeginArea(new Rect(16, 16, width, Screen.height - 32), GUI.skin.box);
            GUILayout.Label(title);
            Notice.Draw();
            GUI.enabled = !Notice.Busy;
            content();
            GUI.enabled = true;
            GUILayout.EndArea();
        }
    }
}
