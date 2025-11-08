using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RandomBatchPhotoSpawner : MonoBehaviour
{
    [Header("Prefab / Resources")]
    public GameObject photoPrefab; // PhotoPrefab (UI Image with PhotoController)
    public string resourcesFolder = "Photos"; // Resources/Photos

    [Header("Batch settings")]
    public int batchSize = 3; // 同時表示枚数
    public float displayInterval = 4f; // 全体の切り替え間隔（秒）
    public float fadeDuration = 0.5f; // フェードイン/アウト時間
    public Vector2 rotationRange = new Vector2(-20f, 20f); // Z回転範囲（degrees）
    public Vector2 margin = new Vector2(50, 50); // 左右上下の余白（ピクセル）

    [Header("Position settings")]
    public Vector2 scaleRange = new Vector2(3.0f, 6.0f); // 画像のスケーリング（任意）
    public bool randomZOrder = true; // 重なりの順をランダムにする

    // 内部
    private Sprite[] allSprites;
    private List<int> shuffledIndices = new List<int>();
    private int nextIndex = 0;

    private List<GameObject> pool = new List<GameObject>();
    private RectTransform canvasRect;

    void Start()
    {
        // Resources からロード
        allSprites = Resources.LoadAll<Sprite>(resourcesFolder);
        if (allSprites == null || allSprites.Length == 0)
        {
            Debug.LogError("Resources/" + resourcesFolder + " にスプライトが見つかりません。");
            return;
        }

        // Canvas の RectTransform を探す（親がCanvas内にあることを想定）
        Canvas parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas == null) {
            Debug.LogError("RandomBatchPhotoSpawner must be placed under a Canvas.");
            return;
        }
        canvasRect = parentCanvas.GetComponent<RectTransform>();

        // インデックスをシャッフル
        PrepareShuffledIndices();

        // 最低限のプールを用意（batchSize分）
        for(int i=0;i<batchSize;i++)
        {
            CreatePoolItem();
        }

        // 開始
        StartCoroutine(BatchLoop());
    }

    void PrepareShuffledIndices()
    {
        shuffledIndices.Clear();
        for (int i = 0; i < allSprites.Length; i++) shuffledIndices.Add(i);
        ShuffleList(shuffledIndices);
        nextIndex = 0;
    }

    void ShuffleList<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int r = Random.Range(i, list.Count);
            T tmp = list[i];
            list[i] = list[r];
            list[r] = tmp;
        }
    }

    GameObject CreatePoolItem()
    {
        GameObject go = Instantiate(photoPrefab, transform);
        go.SetActive(false);
        pool.Add(go);
        return go;
    }

    GameObject GetPoolItem()
    {
        foreach (var g in pool)
            if (!g.activeSelf) return g;
        // 足りなければ追加
        return CreatePoolItem();
    }

    IEnumerator BatchLoop()
    {
        while (true)
        {
            // バッチ分表示（同時）
            List<GameObject> currentBatch = new List<GameObject>();
            for (int i = 0; i < batchSize; i++)
            {
                if (nextIndex >= shuffledIndices.Count)
                {
                    // 一巡したらリシャッフル
                    PrepareShuffledIndices();
                }

                int spriteIdx = shuffledIndices[nextIndex];
                nextIndex++;

                Sprite s = allSprites[spriteIdx];
                GameObject item = GetPoolItem();
                item.SetActive(true);

                // 位置ランダム（Canvas領域内、マージンを考慮）
                Vector2 pos = GetRandomAnchoredPosition(item.GetComponent<RectTransform>());

                // 回転ランダム
                float rotZ = Random.Range(rotationRange.x, rotationRange.y);

                // z-order
                int sibling = 0;
                if (randomZOrder) sibling = Random.Range(0, transform.childCount);
                else sibling = i;

                // スケール
                float scale = 1.6f;
                item.GetComponent<RectTransform>().localScale = Vector3.one * scale;

                // 初期 alpha = 0 は PhotoController が処理
                var ctrl = item.GetComponent<PhotoController>();
                ctrl.StopAndHide(); // 念の為リセット
                ctrl.ShowSprite(s, rotZ, pos, sibling, fadeDuration, displayInterval);

                currentBatch.Add(item);
            }

            // 表示して待機（displayInterval 秒）
            yield return new WaitForSeconds(displayInterval);

            // バッチの非表示（プールへ返却）
            foreach (var item in currentBatch)
            {
                item.SetActive(false);
                var ctrl = item.GetComponent<PhotoController>();
                ctrl.StopAndHide();
            }
        }
    }

    Vector2 GetRandomAnchoredPosition(RectTransform rt)
    {
        // Canvasのサイズを参照して、余白内でランダムに配置
        float canvasW = canvasRect.rect.width;
        float canvasH = canvasRect.rect.height;

        float left = -canvasW / 2f + margin.x + rt.rect.width * 0.5f;
        float right = canvasW / 2f - margin.x - rt.rect.width * 0.5f;
        float bottom = -canvasH / 2f + margin.y + rt.rect.height * 0.5f;
        float top = canvasH / 2f - margin.y - rt.rect.height * 0.5f;

        float x = Random.Range(left, right);
        float y = Random.Range(bottom, top);
        return new Vector2(x, y);
    }
}
