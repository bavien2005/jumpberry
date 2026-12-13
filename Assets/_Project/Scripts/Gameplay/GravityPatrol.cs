using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class GravityPatrol : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D movingBody;
        [SerializeField] private Transform first,second;
        [SerializeField,Min(.1f)] private float period=3;
        [SerializeField] private PlayerController player;
        private float elapsed;
        public void Configure(Rigidbody2D body,Transform a,Transform b,PlayerController actor)
        {movingBody=body;first=a;second=b;player=actor;}
        private void FixedUpdate()
        {
            if(player==null||!player.IsReady||Time.timeScale==0)return;
            elapsed+=Time.fixedDeltaTime;
            float t=.5f-.5f*Mathf.Cos(elapsed*Mathf.PI*2/period);
            movingBody.MovePosition(Vector2.Lerp(first.position,second.position,t));
        }
    }
}
