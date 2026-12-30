using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AntBridge
{
    /// <summary>
    /// Invisible full-screen area behind the buttons that reports taps on the board.
    /// Buttons sit in front of it, so pressing a button never also taps the board.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class TapArea : Graphic, IPointerDownHandler
    {
        public event Action<Vector2> Tapped;

        public void OnPointerDown(PointerEventData eventData) => Tapped?.Invoke(eventData.position);

        protected override void OnPopulateMesh(VertexHelper vertices) => vertices.Clear(); // draws nothing
    }
}
