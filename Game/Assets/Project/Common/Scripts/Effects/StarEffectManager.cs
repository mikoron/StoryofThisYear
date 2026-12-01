//------------------------------------
// StarEffectManager.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using DG.Tweening;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

//------------------------------------
// 星のエフェクト管理
//------------------------------------
public class StarEffectManager : MonoBehaviour
{
    [SerializeField] private GameObject starPrefab;     // 星画像のプレハブ
    [SerializeField] private Transform effectContainer; // 生成場所（Canvasなど）
    [SerializeField] private int starCount = 30;        // 星の数
    
    [SerializeField] private RectTransform spawnArea;   // 星の生成範囲（画面全体を覆うRectTransform）

    private List<Tween> loopTweens = new List<Tween>();
    private List<GameObject> loopStars = new List<GameObject>();

    // キラキラ演出を実行
    public async UniTask PlayStarEffect(CancellationToken token, bool loop = false)
    {
        if(loop)
        {
            // 先に星を生成してループ開始
            for(int i = 0; i < starCount; i++)
            {
                CreateStarLoopInstance();
                await UniTask.Delay(Random.Range(10, 50), cancellationToken: token);
            }
        }
        else
        {
            // 単発
            for(int i = 0; i < starCount; i++)
            {
                CreateStar(token);
                await UniTask.Delay(Random.Range(10, 50), cancellationToken: token);
            }
        }
    }

    // 星エフェクトを生成
    private void CreateStar(CancellationToken token)
    {
        if(starPrefab == null || effectContainer == null) return;

        GameObject star = Instantiate(starPrefab, effectContainer);
        RectTransform rect = star.GetComponent<RectTransform>();
        Image img = star.GetComponent<Image>();

        // 画面全体にランダム配置
        var rootRect = (RectTransform)effectContainer;
        float xRange = rootRect.rect.width / 2f;    // 横幅
        float yRange = rootRect.rect.height / 2f;   // 縦幅

        // spawnAreaを指定している場合はその範囲内でランダム配置
        Vector2 pos = GetRandomPosition();
        rect.anchoredPosition = pos;

        // 初期設定
        float scale = Random.Range(0.5f, 1.2f); // サイズランダム
        rect.localScale = Vector3.zero;         // 最初は隠す
        rect.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360f));

        // アニメーション
        Sequence seq = DOTween.Sequence();

        // 膨らむ
        seq.Append(rect.DOScale(scale, 0.3f).SetEase(Ease.OutBack));

        // くるくる回る
        float rotateDir = Random.value > 0.5f ? 180f : -180f; // 右回りか左回りか
        seq.Join(rect.DORotate(new Vector3(0, 0, rotateDir), 1.5f, RotateMode.LocalAxisAdd));

        // 最後はフェードアウト
        seq.Insert(1.0f, img.DOFade(0f, 0.5f));

        // 完了したら削除
        seq.OnComplete(() => Destroy(star)).SetLink(gameObject);
    }
    public void StopLoop()
    {
        foreach(var t in loopTweens)
            t?.Kill();

        loopTweens.Clear();

        foreach(var s in loopStars)
            if(s != null) Destroy(s);

        loopStars.Clear();
    }

    // 星を生成(ループ用)
    private void CreateStarLoopInstance()
    {
        if(starPrefab == null || effectContainer == null) return;

        GameObject star = Instantiate(starPrefab, effectContainer);
        RectTransform rect = star.GetComponent<RectTransform>();
        Image img = star.GetComponent<Image>();

        ResetStar(rect, img);
        var tween = CreateStarLoop(rect, img).SetLink(star, LinkBehaviour.KillOnDestroy);

        loopTweens.Add(tween);
        loopStars.Add(star);
    }

    // 星をループ
    private Tween CreateStarLoop(RectTransform rect, Image img)
    {
        float scale = Random.Range(0.5f, 1.2f);
        float rotateDir = Random.value > 0.5f ? 180f : -180f;

        rect.localScale = Vector3.zero;
        img.color = new Color(img.color.r, img.color.g, img.color.b, 1f);

        var seq = DOTween.Sequence();
        seq.Append(rect.DOScale(scale, 0.3f).SetEase(Ease.OutBack));
        seq.Join(rect.DORotate(new Vector3(0, 0, rotateDir), 1.5f, RotateMode.LocalAxisAdd));
        seq.Insert(1.0f, img.DOFade(0f, 0.5f));
        seq.AppendCallback(() =>
        {
            // 位置・回転・透明度をリセットして次ループへ
            if(rect == null || img == null || effectContainer == null) return;
            ResetStar(rect, img);
        });
        seq.SetLoops(-1);

        return seq;
    }

    // 星の座標をリセット
    private void ResetStar(RectTransform rect, Image img)
    {
        // 画面内にランダム配置
        var rootRect = (RectTransform)effectContainer;
        float xRange = rootRect.rect.width / 2f;
        float yRange = rootRect.rect.height / 2f;

        // spawnAreaを指定している場合はその範囲内でランダム配置
        Vector2 pos = GetRandomPosition();
        rect.anchoredPosition = pos;

        // スケールと回転を初期化
        rect.localScale = Vector3.zero;
        rect.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360f));

        // 透明度を戻す
        var c = img.color;
        img.color = new Color(c.r, c.g, c.b, 1f);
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