//------------------------------------
// CameraResizer.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;

namespace IcePuzzle
{
    //------------------------------------
    // カメラの正投影サイズを自動更新
    //------------------------------------
    public class CameraResizer : MonoBehaviour
    {
        private Vector2 targetResolution = new Vector2(ScreenUtility.WIDTH, ScreenUtility.HEIGHT);

        [SerializeField] 
        private float targetOrthographicSize = 5;

        private Camera mainCam;

        private void Awake()
        {
            mainCam = GetComponent<Camera>();
        }

        private void Update()
        {
            // カメラの正投影サイズのサイズ変更
            ResizeCameraOrthographicSize();
        }

        // カメラの正投影サイズのサイズ変更
        private void ResizeCameraOrthographicSize()
        {
            Vector2 vecCurrentResolution = new Vector2(Screen.width, Screen.height);
            float targetAspect = targetResolution.x / targetResolution.y;
            float currentAspect = vecCurrentResolution.x / vecCurrentResolution.y;

            if(currentAspect >= targetAspect)
            {
                mainCam.orthographicSize = targetOrthographicSize;
                return;
            }

            float orthoGraphicSize = targetOrthographicSize * (targetAspect / currentAspect);
            mainCam.orthographicSize = orthoGraphicSize;
        }
    }
}