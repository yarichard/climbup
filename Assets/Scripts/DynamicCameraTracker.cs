using UnityEditor;
using UnityEngine;
using Unity.Cinemachine;

public class DynamicCameraTracker : MonoBehaviour
{
    [SerializeField]
    private CinemachineCamera cineCamera;

    [SerializeField]
    private CinemachineCamera cineCameraClimber1;

    [SerializeField]
    private CinemachineCamera cineCameraClimber2;

    private GameManager gameManager;

    [SerializeField]
    private float maxDistanceBeforeFocusChange = 10f;

    private bool isFocusingOnLowest = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        gameManager = gameObject.GetComponent<GameManager>();
        isFocusingOnLowest = false;
    }

    // Update is called once per frame
    void Update()
    {
        float curDistance = gameManager.GetDistanceBetweenClimbers();
        GameObject player1 = gameManager.GetPlayer1();
        GameObject player2 = gameManager.GetPlayer2();

        if (isFocusingOnLowest == false)
        {
            CinemachineCamera lowerPlayerCamera = player1.transform.position.y < player2.transform.position.y ? cineCameraClimber1 : cineCameraClimber2;

            if (curDistance > maxDistanceBeforeFocusChange)
            {
                isFocusingOnLowest = true;
                ActivateCamera(lowerPlayerCamera);
            }
        }
        else
        {
            if (curDistance <= maxDistanceBeforeFocusChange)
            {
                isFocusingOnLowest = false;
                ActivateCamera(cineCamera);
            }
        }
    }
    
    private void ActivateCamera(CinemachineCamera camera)
    {
        cineCamera.Priority = 0;
        cineCameraClimber1.Priority = 0;
        cineCameraClimber2.Priority = 0;
        camera.Priority = 10;
    }
}
