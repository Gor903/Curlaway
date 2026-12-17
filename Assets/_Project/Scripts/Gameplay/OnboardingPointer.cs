using Curlaway.Core;
using UnityEngine;

namespace Curlaway.Gameplay
{
    // A hand that follows a line's head, or the hint button, while a teaching level asks the player to try something.
    public sealed class OnboardingPointer : MonoBehaviour
    {
        [SerializeField] RectTransform hand;
        [SerializeField] BoardCamera boardCamera;
        [SerializeField] RectTransform hintButton;

        Board board;

        public PointerTarget Target { get; private set; }
        public bool IsVisible => hand.gameObject.activeSelf;
        public Vector2 ScreenPosition { get; private set; }

        public void Show(PointerTarget target, Board current)
        {
            Target = target;
            board = current;
            hand.gameObject.SetActive(target.Visible);
            Place();
        }

        public void Hide()
        {
            Target = new PointerTarget(false, Board.Empty);
            hand.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            Place();
        }

        void Place()
        {
            if (!Target.Visible) return;
            if (Target.AtHintButton)
            {
                ScreenPosition = hintButton.position;
            }
            else if (board != null && board.HasLine(Target.LineId))
            {
                Line line = board.GetLine(Target.LineId);
                Vec2 head = Vec2.CenterOf(line.Cells[line.Length - 1]);
                ScreenPosition = boardCamera.BoardToScreen(new Vector2(head.X, head.Y));
            }
            else
            {
                Hide();
                return;
            }
            hand.position = ScreenPosition;
        }
    }
}
