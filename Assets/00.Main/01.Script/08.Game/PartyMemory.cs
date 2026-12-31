using System;
using UnityEngine;

namespace SlimeRancher
{
    // Keep the original photograph and only the patch exposed when the hat lifts.
    // Both belong to the same save transaction, including its backup.
    [Serializable]
    internal sealed class PartyMemory
    {
        [SerializeField] string portrait, patch;
        [SerializeField] Vector2 anchor;
        internal Vector2 Anchor => anchor;
        internal const int Width=1600, Height=900, PatchWidth=400, PatchHeight=300;
        internal int X => Mathf.Clamp(Mathf.RoundToInt(anchor.x*Width)-200,0,Width-PatchWidth);
        internal int Y => Mathf.Clamp(Mathf.RoundToInt(anchor.y*Height)-130,0,Height-PatchHeight);

        internal PartyMemory(Texture2D shot, Texture2D bare, Vector2 point)
        {
            anchor=point;
            portrait=Convert.ToBase64String(shot.EncodeToPNG());
            var tile=new Texture2D(PatchWidth,PatchHeight,TextureFormat.RGB24,false);
            try
            {
                tile.SetPixels(bare.GetPixels(X,Y,PatchWidth,PatchHeight));
                tile.Apply();
                patch=Convert.ToBase64String(tile.EncodeToPNG());
            }
            finally { UnityEngine.Object.Destroy(tile); }
        }

        internal bool Valid() => anchor.x>=0 && anchor.x<=1 && anchor.y>=0 && anchor.y<=1 &&
            !string.IsNullOrEmpty(portrait) && !string.IsNullOrEmpty(patch);

        static Texture2D Decode(string data,int w,int h)
        {
            byte[] bytes=Convert.FromBase64String(data);
            int Dimension(int i) => bytes[i]<<24 | bytes[i+1]<<16 | bytes[i+2]<<8 | bytes[i+3];
            if(bytes.Length<32 || bytes[0]!=137 || Dimension(16)!=w || Dimension(20)!=h)
                throw new FormatException("Invalid photo size");
            var tex=new Texture2D(2,2,TextureFormat.RGB24,false);
            if(tex.LoadImage(bytes)) return tex;
            UnityEngine.Object.Destroy(tex);
            throw new FormatException("Invalid party photo");
        }

        internal Texture2D LoadPortrait() => Decode(portrait,Width,Height);

        internal Texture2D WithoutHat(Texture2D shot)
        {
            var tile=Decode(patch,PatchWidth,PatchHeight);
            try
            {
                var copy=UnityEngine.Object.Instantiate(shot);
                copy.SetPixels(X,Y,PatchWidth,PatchHeight,tile.GetPixels());
                copy.Apply();
                return copy;
            }
            finally { UnityEngine.Object.Destroy(tile); }
        }
    }
}
