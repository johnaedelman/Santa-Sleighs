using UnityEngine;

public enum SurfaceType { Snow, Concrete }

public class GroundSurface : MonoBehaviour
{
    public SurfaceType surface = SurfaceType.Concrete;
}

// Add this to any concreteesk surface so it plays the 
// correct sound effects when walking on it.