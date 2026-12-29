using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class Virus : MonoBehaviour, IClick
    {
        public void Click()
        {
            GameObject.FindGameObjectWithTag("LevelOne").GetComponent<LevelOneController>().ChangeCount();
            Destroy(gameObject);
        }
    }
}
