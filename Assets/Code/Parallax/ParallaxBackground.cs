using UnityEngine;

namespace Game.Parallax
{
    public class ParallaxBackground : MonoBehaviour
    {
        private Camera _camera;
        [SerializeField] private ParallaxLayer[] _backgroundLayers;
        private float _lastCameraPositionX;
        private float _cameraHalfWidth;

        private void Awake()
        {
            _camera = Camera.main;
            _cameraHalfWidth = _camera.orthographicSize * _camera.aspect;//半宽=半高×纵横比
            CalculateBackgroundWidth();
        }

        private void Update()
        {
            float currentCameraPositionX = _camera.transform.position.x;
            float distanceToMove = currentCameraPositionX - _lastCameraPositionX;
            _lastCameraPositionX = currentCameraPositionX;

            float cameraLeftEdge = currentCameraPositionX - _cameraHalfWidth;
            float cameraRightEdge = currentCameraPositionX + _cameraHalfWidth;

            foreach (ParallaxLayer layer in _backgroundLayers)
            {
                layer.Move(distanceToMove);
                layer.LoopBackground(cameraLeftEdge, cameraRightEdge);
            }
        }

        private void CalculateBackgroundWidth()
        {
            foreach (ParallaxLayer layer in _backgroundLayers)
            {
                layer.CalculateImageWidth();
            }
        }
    }
}
