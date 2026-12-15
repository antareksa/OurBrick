using UnityEngine;
using UnityEngine.UI;

namespace PaddleGame
{
    /// <summary>
    /// Pixelates the playfield. The field camera draws into a small, point-filtered texture and that texture is
    /// shown behind the HUD, so the bricks, balls, paddle, sparks and numbers all get the same chunky pixels
    /// while the HUD stays sharp. Each field pixel is a whole number of screen pixels, so none are uneven.
    /// </summary>
    public class PixelField : MonoBehaviour
    {
        private Camera _field;
        private RawImage _image;
        private Camera _screenCamera;
        private RenderTexture _texture;
        private int _scale = 1;

        /// <summary>True while the field is drawn through the small texture.</summary>
        public bool Active => _texture != null;
        /// <summary>Screen pixels per field pixel.</summary>
        public int Scale => _scale;

        public void Init(Camera field, Transform canvas)
        {
            _field = field;

            // Something has to draw to the screen once the field camera draws into the texture: an empty camera.
            GameObject screen = new GameObject("Screen Camera");
            screen.transform.SetParent(transform, false);
            _screenCamera = screen.AddComponent<Camera>();
            _screenCamera.cullingMask = 0;
            _screenCamera.clearFlags = CameraClearFlags.SolidColor;
            _screenCamera.backgroundColor = field.backgroundColor;
            _screenCamera.orthographic = true;
            _screenCamera.depth = field.depth - 1f;
            _screenCamera.enabled = false;

            GameObject view = new GameObject("PixelField", typeof(RectTransform), typeof(RawImage));
            view.transform.SetParent(canvas, false);
            RectTransform rect = (RectTransform)view.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _image = view.GetComponent<RawImage>();
            _image.raycastTarget = false;
            _image.enabled = false;
            // Behind every panel of the HUD.
            view.transform.SetAsFirstSibling();
        }

        /// <summary>Turns it on or off and keeps the texture the right size. `orthoSize` is the field camera's half height in world units.</summary>
        public void Apply(bool on, float pixelsPerUnit, float orthoSize)
        {
            if (!on || Screen.width < 2 || Screen.height < 2)
            {
                Release();
                return;
            }

            // The nearest whole number of screen pixels per field pixel to the look asked for.
            float screenPerUnit = Screen.height / (2f * orthoSize);
            _scale = Mathf.Max(1, Mathf.RoundToInt(screenPerUnit / Mathf.Max(1f, pixelsPerUnit)));
            int width = Mathf.CeilToInt(Screen.width / (float)_scale);
            int height = Mathf.CeilToInt(Screen.height / (float)_scale);

            if (_texture == null || _texture.width != width || _texture.height != height)
            {
                if (_texture != null) Destroy(_texture);
                _texture = new RenderTexture(width, height, 24, RenderTextureFormat.Default)
                {
                    name = "PixelField",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    antiAliasing = 1,
                    useMipMap = false,
                };
                _texture.Create();
            }

            _field.targetTexture = _texture;
            _image.texture = _texture;
            _image.enabled = true;
            _screenCamera.backgroundColor = _field.backgroundColor;
            _screenCamera.enabled = true;
        }

        private void Release()
        {
            if (_texture == null) return;
            _field.targetTexture = null;
            _image.enabled = false;
            _screenCamera.enabled = false;
            Destroy(_texture);
            _texture = null;
        }

        /// <summary>A screen position (pixels) as the field camera sees it: the camera now measures in texture pixels.</summary>
        public Vector2 ToFieldPixels(Vector2 screen)
        {
            if (_texture == null) return screen;
            return new Vector2(screen.x * _texture.width / Screen.width, screen.y * _texture.height / Screen.height);
        }

        /// <summary>Moves a camera position onto the field's pixel grid, so a shaking camera steps from pixel to pixel instead of smearing.</summary>
        public Vector3 Snap(Vector3 position, float orthoSize)
        {
            if (_texture == null) return position;
            float texel = 2f * orthoSize / _texture.height;
            position.x = Mathf.Round(position.x / texel) * texel;
            position.y = Mathf.Round(position.y / texel) * texel;
            return position;
        }

        private void OnDestroy()
        {
            if (_texture != null) Destroy(_texture);
        }
    }
}
