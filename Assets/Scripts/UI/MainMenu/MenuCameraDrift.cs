using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pulsar.UI
{
/// <summary>
/// Drifts the camera and background ships together in the main menu and
/// restores their positions when leaving it.
/// </summary>
[RequireComponent(typeof(CinemachineCamera))]
[DefaultExecutionOrder(-100)]
public class MenuCameraDrift : MonoBehaviour
{
    [SerializeField]
    private Vector2 velocity = new Vector2(0.35f, 0.15f);

    private Vector3 _startPosition;
    private Vector3 _offset;
    private Transform _ships;
    private Vector3 _shipsStartPosition;
    private bool _isDrifting;

    private void Awake()
    {
        _startPosition = transform.position;
    }

    private void Update()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "MainMenu")
        {
            if (_isDrifting)
            {
                transform.position = _startPosition;
                if (_ships)
                {
                    _ships.position = _shipsStartPosition;
                }

                _offset = Vector3.zero;
                _ships = null;
                _isDrifting = false;
            }

            return;
        }

        if (!_isDrifting)
        {
            _isDrifting = true;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "Ships")
                {
                    _ships = root.transform;
                    _shipsStartPosition = _ships.position;
                    break;
                }
            }
        }

        _offset += (Vector3)(velocity * Time.unscaledDeltaTime);
        transform.position = _startPosition + _offset;
        if (_ships)
        {
            _ships.position = _shipsStartPosition + _offset;
        }
    }
}
}
