using System.Collections.Generic;
using UnityEngine;

namespace Features.Dices
{
    [CreateAssetMenu(fileName = "DiceFace", menuName = "Data/DiceFace")]
    public class DiceFaceArtHolder : ScriptableObject
    {
        [SerializeField] private Dictionary<DiceFaceType, Sprite> Faces = new Dictionary<DiceFaceType, Sprite>();

        public Sprite GetFace(DiceFaceType faceType) => Faces[faceType];
    }
}