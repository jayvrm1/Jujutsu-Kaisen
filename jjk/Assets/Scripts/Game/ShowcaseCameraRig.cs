using UnityEngine;

/// <summary>
/// Drives subtle cinematic camera sway in MainMenu and smooth 3D character rotation
/// + character-specific lighting transitions in CharacterSelect.
/// </summary>
public class ShowcaseCameraRig : MonoBehaviour
{
    [Header("Camera Sway")]
    [SerializeField] private Vector3 lookAtPoint = new Vector3(0f, 1.1f, 0f);
    [SerializeField] private float swayAmplitudeX = 0.35f;
    [SerializeField] private float swayAmplitudeY = 0.12f;
    [SerializeField] private float swaySpeed = 0.45f;

    [Header("Optional Character Turntable (CharacterSelect)")]
    [SerializeField] private Transform gojoModel;
    [SerializeField] private Transform sukunaModel;
    [SerializeField] private Light accentLight;
    [SerializeField] private float rotationSpeed = 28f;

    private Vector3 _basePos;

    void Start()
    {
        _basePos = transform.position;
    }

    void Update()
    {
        float t = Time.time * swaySpeed;
        transform.position = _basePos + new Vector3(Mathf.Sin(t) * swayAmplitudeX, Mathf.Cos(t * 0.8f) * swayAmplitudeY, 0f);
        transform.LookAt(lookAtPoint);

        if (gojoModel != null && gojoModel.gameObject.activeSelf)
        {
            gojoModel.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        }
        if (sukunaModel != null && sukunaModel.gameObject.activeSelf)
        {
            sukunaModel.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        }
    }

    public void ShowCharacter(bool showGojo)
    {
        if (gojoModel != null) gojoModel.gameObject.SetActive(showGojo);
        if (sukunaModel != null) sukunaModel.gameObject.SetActive(!showGojo);
        if (accentLight != null)
        {
            accentLight.color = showGojo ? new Color(0.20f, 0.78f, 1.0f, 1f) : new Color(0.95f, 0.18f, 0.22f, 1f);
        }
    }
}
