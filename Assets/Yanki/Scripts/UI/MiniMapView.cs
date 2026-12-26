using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Köşedeki küçük harita. Yukarısı hep kameranın baktığı yöndür: kâğıt oyuncunun altında kayar ve döner.
    /// Hedef dışarıda kalırsa simgesi çemberin kenarında durup yönü gösterir.
    /// </summary>
    public class MiniMapView : MonoBehaviour
    {
        [SerializeField] MapSheet sheet;
        [SerializeField] RectTransform player, target, north;
        [SerializeField] CanvasGroup group;
        [Tooltip("Mektup aynı köşede açılır; o okunurken harita çekilir")] [SerializeField] UiFade letter;
        [SerializeField] float radius = 112f, edge = 26f;

        void LateUpdate()
        {
            if (!GameManager.Instance.IsPlaying) return;
            group.alpha = Mathf.MoveTowards(group.alpha, letter.Visible ? 0f : 1f, Time.deltaTime * 4f);
            var me = PlayerStealth.Instance.transform;
            float yaw = Camera.main.transform.eulerAngles.y;
            var turn = Quaternion.Euler(0f, 0f, yaw);
            Vector2 here = sheet.At(me.position);

            var paper = (RectTransform)sheet.transform;
            paper.localRotation = turn;
            paper.anchoredPosition = turn * -here;
            sheet.KeepUpright(yaw);
            player.localRotation = Quaternion.Euler(0f, 0f, yaw - me.eulerAngles.y);

            Vector2 way = turn * (sheet.At(sheet.Objectives.CurrentTarget()) - here);
            target.anchoredPosition = Vector2.ClampMagnitude(way, radius - edge);
            north.anchoredPosition = turn * Vector2.up * radius;
        }
    }
}
