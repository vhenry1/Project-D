using UnityEngine;

// Moves a background layer along with the camera by a fraction of the camera's movement.
// factor 1 = stuck to the camera (sky), 0 = doesn't move (gameplay layer),
// in between = far-away layers that scroll slower, which gives a sense of depth.
// Technique reference: standard 2D parallax scrolling (e.g. Unity Learn "2D Parallax").
[ExecuteAlways]
public class Parallax : MonoBehaviour
{
    [Range(0f, 1f)]
    [SerializeField] private float factor = 0.5f;
    [Tooltip("Where this layer sits when the camera is at the reference position.")]
    [SerializeField] private Vector3 basePosition;
    [Tooltip("Camera position the layer was laid out for (the level's start).")]
    [SerializeField] private Vector3 referenceCameraPosition;

    private Transform cam;

    public void Setup(float layerFactor, Vector3 cameraStart)
    {
        factor = layerFactor;
        basePosition = transform.position;
        referenceCameraPosition = cameraStart;
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying)
        {
            return; // keep the layout as built while editing
        }
        if (cam == null)
        {
            Camera main = Camera.main;
            if (main == null) return;
            cam = main.transform;
        }
        Apply(cam.position);
    }

    /// <summary>Places the layer as it should look with the camera at cameraPosition.</summary>
    public void Apply(Vector3 cameraPosition)
    {
        Vector3 delta = cameraPosition - referenceCameraPosition;
        transform.position = basePosition + new Vector3(delta.x * factor, delta.y * factor, 0f);
    }
}
