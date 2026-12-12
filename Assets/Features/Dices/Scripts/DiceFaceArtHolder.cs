using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Features.Dices
{
    [Serializable]
    public class DiceFaceSpriteEntry
    {
        [HorizontalGroup("Row"), LabelWidth(80)]
        [SerializeField] private DiceFaceType _faceType;

        [HorizontalGroup("Row"), PreviewField(50, ObjectFieldAlignment.Right), HideLabel]
        [SerializeField] private Sprite _sprite;

        public DiceFaceType FaceType => _faceType;
        public Sprite Sprite => _sprite;
    }

    [CreateAssetMenu(fileName = "DiceFaceArtHolder", menuName = "Data/DiceFaceArtHolder")]
    public class DiceFaceArtHolder : ScriptableObject
    {
        [SerializeField, ListDrawerSettings(ShowFoldout = false)]
        private List<DiceFaceSpriteEntry> _faces = new List<DiceFaceSpriteEntry>();

        private Dictionary<DiceFaceType, Sprite> _lookup;

        public Sprite GetFace(DiceFaceType faceType)
        {
            BuildLookup();
            return _lookup.TryGetValue(faceType, out var sprite) ? sprite : null;
        }

        private void BuildLookup()
        {
            if (_lookup != null) return;
            _lookup = new Dictionary<DiceFaceType, Sprite>();
            foreach (var entry in _faces)
                _lookup[entry.FaceType] = entry.Sprite;
        }

        private void OnValidate()
        {
            _lookup = null;
        }
    }
}
