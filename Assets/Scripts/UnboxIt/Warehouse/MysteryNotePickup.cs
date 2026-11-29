using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Tờ vận đơn 1987 & các mẩu giấy ghi chú bí ẩn giữa các tầng bọc (GDD Mục 5).
    /// </summary>
    public class MysteryNotePickup : MonoBehaviour, IInteractable
    {
        private string _title;
        private string _body;
        private bool _collectOnRead;
        private bool _wasRead;

        public void Initialize(string title, string body, bool collectOnRead)
        {
            _title = title;
            _body = body;
            _collectOnRead = collectOnRead;
        }

        public string GetInteractionPrompt()
        {
            return $"[E] Đọc: {_title}";
        }

        public bool CanInteract() => true;

        public void OnInteract(GameObject interactor)
        {
            ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.PaperRustle, 0.7f);
            if (!_wasRead)
            {
                _wasRead = true;
                if (UnboxItGameManager.Instance != null)
                {
                    UnboxItGameManager.Instance.Stats.NotesReadCount++;
                }
            }

            UnboxItEvents.RaiseNoteOpened(_title, _body);

            if (_collectOnRead)
            {
                Destroy(gameObject);
            }
            else
            {
                // Nếu là tờ vận đơn dán ngoài Tầng 1, cho rơi xuống đất gọn gàng sau khi đọc để không lơ lửng khi bóc Tầng 1
                if (GetComponent<Rigidbody>() == null)
                {
                    Rigidbody rb = gameObject.AddComponent<Rigidbody>();
                    rb.mass = 0.15f;
                    rb.AddForce(Vector3.back * 1.2f, ForceMode.Impulse);
                }
            }
        }
    }
}
