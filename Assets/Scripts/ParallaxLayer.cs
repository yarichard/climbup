using UnityEngine;

namespace Platformer.View
{
    /// <summary>
    /// Used to move a transform relative to the main camera position with a scale factor applied.
    /// This is used to implement parallax scrolling effects on different branches of gameobjects.
    /// </summary>
    public class ParallaxLayer : MonoBehaviour
    {
        /// <summary>
        /// Movement of the layer is scaled by this value.
        /// </summary>
        //public Vector3 movementScale = Vector3.one;

        //Transform _camera;
        private float startPosX, startPosY, length;

        [SerializeField]
        private GameObject cam;

        [SerializeField]
        private float parallaxEffectX;

        [SerializeField]
        private float parallaxEffectY;

        void Awake()
        {
            //_camera = Camera.main.transform;
        }

        void Start()
        {
            startPosX = transform.position.x;
            startPosY = transform.position.y;
            length = GetComponent<SpriteRenderer>().bounds.size.x;
        }

        void LateUpdate()
        {
            //transform.position = Vector3.Scale(cam.transform.position, new Vector3(parallaxEffectX, parallaxEffectX, parallaxEffectX));
        }

        void FixedUpdate()
        {
            float distanceX = cam.transform.position.x * parallaxEffectX; // 1 = move with cam, 0 = stay in place
            float distanceY = cam.transform.position.y * parallaxEffectY;
            transform.position = new Vector3(startPosX + distanceX, startPosY + distanceY, transform.position.z);

            float movement = cam.transform.position.x * (1 - parallaxEffectX);
            if (movement > startPosX + length) 
                startPosX += length;
            else if (movement < startPosX - length) 
                startPosX -= length;
        }

    }
}