using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameLogic;
using GameProto;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class GuideSkipButtonTests
{
    [UnityTest]
    public IEnumerator EnglishSkipUsesArtworkAndStillAdvancesTheGuide()
    {
        yield return OfflineMergeBoardTests.LoadLogin();
        yield return OfflineMergeBoardTests.Click(GameObject.Find("MergeGmEntry"));
        string commandLabel = TbGmConfig.DataList.Single(row => row.GmOrder == "merge_offline").GmDesc;
        Button offline = null;
        yield return OfflineMergeBoardTests.WaitFor(() =>
        {
            offline = Object.FindObjectsOfType<Button>().FirstOrDefault(button =>
                button.GetComponentInChildren<Text>()?.text == commandLabel);
            return offline != null;
        }, "GM 面板显示离线棋盘入口");
        yield return OfflineMergeBoardTests.Click(offline.gameObject);
        yield return OfflineMergeBoardTests.OpenBoard(GameModule.OfflineMergeBoard);

        const int groupId = 910011;
        var step = new GuideStepConfig
        {
            GuideId = groupId,
            GroupId = groupId,
            StepId = 1,
            Skippable = true,
            SkipScope = EGuideSkipScope.Group,
            GuideType = EGuideType.WeakGuide,
            MaskShape = EGuideMaskShape.None
        };
        var group = new GuideGroupConfig { GroupId = groupId, FirstStepId = step.StepId, Enabled = true };
        var locales = GameModule.LocalizationModule;
        var previous = locales.CurrentLanguage;
        Assert.That(GuideMgr.Instance.IsRunning, Is.False);
        Assert.That(TbGuideGroupConfig.DataMap.ContainsKey(groupId), Is.False);
        Assert.That(TbGuideStepConfig.GroupedDataMap.ContainsKey(groupId), Is.False);
        TbGuideGroupConfig.DataMap.Add(groupId, group);
        TbGuideStepConfig.GroupedDataMap.Add(groupId, new List<GuideStepConfig> { step });
        try
        {
            locales.SetLanguage(LocalAreaType.CN);
            Assert.That(GuideMgr.Instance.TryStartGuide(groupId), Is.True);
            yield return OfflineMergeBoardTests.WaitFor(() => GameObject.Find("m_btnSkip") != null, "中文引导显示跳过按钮");
            var chinese = GameObject.Find("m_btnSkip").GetComponent<Button>();
            Assert.That(chinese.image.sprite == null, Is.True);
            Assert.That(chinese.GetComponentInChildren<Text>().isActiveAndEnabled, Is.True);
            yield return OfflineMergeBoardTests.Capture("v11-guide-skip-cn");
            GuideMgr.Instance.AbortCurrentGuide();
            yield return OfflineMergeBoardTests.WaitFor(() => GameObject.Find("m_btnSkip") == null, "关闭中文引导");

            locales.SetLanguage(LocalAreaType.EN);
            step.Skippable = false;
            Assert.That(GuideMgr.Instance.TryStartGuide(groupId), Is.True);
            yield return OfflineMergeBoardTests.WaitFor(() => GameObject.Find("GuideUI") != null, "显示不可跳过的英文引导");
            Assert.That(GameObject.Find("m_btnSkip"), Is.Null);
            GuideMgr.Instance.AbortCurrentGuide();
            yield return OfflineMergeBoardTests.WaitFor(() => GameObject.Find("GuideUI") == null, "关闭不可跳过的引导");

            step.Skippable = true;
            Assert.That(GuideMgr.Instance.TryStartGuide(groupId), Is.True);
            yield return OfflineMergeBoardTests.WaitFor(() => GameObject.Find("m_btnSkip") != null, "英文引导显示跳过按钮");
            var english = GameObject.Find("m_btnSkip").GetComponent<Button>();
            Assert.That(english.image.sprite.name, Is.EqualTo("img_skip1"));
            Assert.That(english.image.preserveAspect, Is.True);
            Assert.That(english.GetComponentInChildren<Text>().isActiveAndEnabled, Is.False);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            var rect = (RectTransform)english.transform;
            var raycaster = english.GetComponentInParent<GraphicRaycaster>();
            float deadline = Time.realtimeSinceStartup + 4f;
            bool reachable;
            do
            {
                Canvas.ForceUpdateCanvases();
                pointer.position = RectTransformUtility.WorldToScreenPoint(
                    raycaster.eventCamera, rect.TransformPoint(rect.rect.center));
                EventSystem.current.RaycastAll(pointer, hits);
                reachable = hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(english.transform);
                if (!reachable)
                    yield return null;
            } while (!reachable && Time.realtimeSinceStartup < deadline);
            Assert.That(reachable, Is.True,
                $"跳过按钮未命中。画面点 {pointer.position}，射线器={raycaster.isActiveAndEnabled}，命中 {string.Join(", ", hits.Select(hit => $"{hit.gameObject.name} ({hit.sortingOrder})"))}");
            yield return OfflineMergeBoardTests.Capture("v11-guide-skip-en");
            ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
            yield return OfflineMergeBoardTests.WaitFor(() => !GuideMgr.Instance.IsRunning, "跳过结束当前引导");
        }
        finally
        {
            GuideMgr.Instance.AbortCurrentGuide();
            TbGuideStepConfig.GroupedDataMap.Remove(groupId);
            TbGuideGroupConfig.DataMap.Remove(groupId);
            locales.SetLanguage(previous);
            GameModule.UIModule.CloseWindow<GmMergeBoardUI>();
        }
    }
}

