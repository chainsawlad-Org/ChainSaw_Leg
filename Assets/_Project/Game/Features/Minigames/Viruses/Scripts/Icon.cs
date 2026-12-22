using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class Icon : MonoBehaviour, IClick
    {
        //[SerializeField] private bool isActivate;
        [SerializeField] private GameObject window;
        public void Click()
        { 
           window.SetActive(true);
            
        }
    }
}
