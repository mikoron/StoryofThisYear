//------------------------------------
// SmokeEffectManager.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;
using UnityEngine.UI;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;

//------------------------------------
// 煙エフェクト管理
//------------------------------------
public class SmokeEffectManager : MonoBehaviour
{
    [SerializeField] private GameObject smokePrefab;    // 煙の画像のプレハブ
    [SerializeField] private Transform effectContainer; // 生成場所（盤面の親など）
    [SerializeField] private int smokeCount = 20;       // 煙の数

    [SerializeField] private RectTransform spawnArea;   // 生成範囲（画面全体を覆うRectTransform）

    // モクモク演出を実行
    public async UniTask PlaySmokeEffect(CancellationToken token, bool bPlaySound = false)
    {
        if(bPlaySound)
        {
            Debug.Log("Play Smoke Sound");
            //@SoundManager.Instance.PlaySound(AudioID.SE_TUTO_SMOKE_EFFECT);
        }

        // 煙をランダムにばら撒く
        for(int i = 0; i < smokeCount; i++)
        {
            CreateSmoke(token);
            await UniTask.Delay(50, cancellationToken: token);
        }
    }

    // 煙エフェクトを生成
    private void CreateSmoke(CancellationToken token)
    {
        // プレハブ生成
        GameObject smoke = Instantiate(smokePrefab, effectContainer);
        RectTransform rect = smoke.GetComponent<RectTransform>();
        Image img = smoke.GetComponent<Image>();

        // spawnAreaを指定している場合はその範囲内でランダム配置
        Vector2 pos = GetRandomPosition();
        rect.anchoredPosition = pos;

        // 初期設定（小さく、回転もランダムに）
        rect.localScale = Vector3.zero;
        rect.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360f));
        img.color = new Color(1f, 1f, 1f, 0.75f);

        // 膨らみながらフェードアウト
        Sequence seq = DOTween.Sequence();

        // バッと膨らむ
        seq.Append(rect.DOScale(Random.Range(3.0f, 5.0f), 0.75f).SetEase(Ease.OutBack));
        // ふわっと消える
        seq.Join(img.DOFade(0f, 0.5f).SetDelay(0.2f));

        // 完了したら削除
        seq.OnComplete(() => Destroy(smoke)).SetLink(gameObject);
    }


    // 画面内のランダムな位置を取得
    private Vector2 GetRandomPosition()
    {
        RectTransform areaRect = spawnArea != null
        ? spawnArea
        : effectContainer as RectTransform;

        if(areaRect == null)
        {
            return Vector2.zero;
        }

        Rect rect = areaRect.rect;

        float x = Random.Range(rect.xMin, rect.xMax);
        float y = Random.Range(rect.yMin, rect.yMax);

        return new Vector2(x, y);
    }
}