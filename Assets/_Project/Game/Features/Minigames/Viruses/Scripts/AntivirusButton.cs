using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class AntivirusButton : MonoBehaviour, IClick
    {
        [SerializeField] private GameObject bar;
        public void Click()
        {
            bar.SetActive(true);
            gameObject.SetActive(false);
        }
    }
}
