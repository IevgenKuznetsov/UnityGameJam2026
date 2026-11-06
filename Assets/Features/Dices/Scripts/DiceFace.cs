using UnityEngine;

namespace Features.Dices
{
    public class DiceFace : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _diceFaceArt;
        [SerializeField] private DiceFaceType _face;
        [SerializeField] private float _faceWeight;
        public DiceFaceType Face => _face;
        public float FaceWeight => _faceWeight;

        public void SetDiceFace(DiceFaceType face, Sprite sprite)
        {
            _face = face;
            _diceFaceArt.sprite = sprite;
        }

        public void SetWeight(float weight) =>
            _faceWeight = weight;
    }
}