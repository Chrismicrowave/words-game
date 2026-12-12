using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[TestFixture]
public sealed class SettingsPanelControllerDeletionTests
{
    private GameObject eventSystemObject;
    private EventSystem eventSystem;
    private EventSystem previousEventSystem;
    private GameObject previousSelectedObject;
    private InputHandler previousInputHandler;
    private GameObject controllerObject;
    private GameObject dialogRoot;
    private Button deleteButton;
    private Button confirmButton;
    private Button cancelButton;
    private TMP_Text bodyText;
    private TMP_Text statusText;
    private CanvasGroup settingsCardCanvasGroup;
    private Component controller;
    private Type controllerType;
    private int deleteCallCount;
    private GameResetResult nextResult;

    [SetUp]
    public void SetUp()
    {
        deleteCallCount = 0;
        nextResult = null;
        previousInputHandler = Services.Get<InputHandler>();
        Services.Register<InputHandler>(null);

        previousEventSystem = EventSystem.current;
        previousSelectedObject = previousEventSystem != null
            ? previousEventSystem.currentSelectedGameObject
            : null;
        eventSystemObject = new GameObject("Player data confirmation EventSystem test");
        eventSystem = eventSystemObject.AddComponent<EventSystem>();
        MethodInfo eventSystemOnEnable = typeof(EventSystem).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
        eventSystemOnEnable?.Invoke(eventSystem, null);
        EventSystem.current = eventSystem;

        controllerType = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("SettingsPanelController", false))
            .FirstOrDefault(type => type != null);
        Assert.IsNotNull(controllerType, "SettingsPanelController should be present in Assembly-CSharp.");

        controllerObject = new GameObject("Settings panel deletion test", typeof(RectTransform));
        controllerObject.SetActive(false);
        controller = controllerObject.AddComponent(controllerType);

        deleteButton = CreateButton("Delete Player Data", controllerObject.transform);
        GameObject cardObject = new GameObject("Settings card", typeof(RectTransform), typeof(CanvasGroup));
        cardObject.transform.SetParent(controllerObject.transform, false);
        settingsCardCanvasGroup = cardObject.GetComponent<CanvasGroup>();

        dialogRoot = new GameObject("Confirmation overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dialogRoot.transform.SetParent(controllerObject.transform, false);
        dialogRoot.GetComponent<Image>().raycastTarget = true;
        dialogRoot.SetActive(false);

        GameObject card = new GameObject("Dialog card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        card.transform.SetParent(dialogRoot.transform, false);
        confirmButton = CreateButton("Confirm delete", card.transform);
        cancelButton = CreateButton("Cancel delete", card.transform);

        bodyText = CreateText("Delete scope", card.transform);
        GameObject statusObject = CreateText("Delete result", card.transform).gameObject;
        statusText = statusObject.GetComponent<TMP_Text>();
        statusObject.SetActive(false);

        SetField("deletePlayerDataButton", deleteButton);
        SetField("settingsCardCanvasGroup", settingsCardCanvasGroup);
        SetField("deletePlayerDataConfirmationRoot", dialogRoot);
        SetField("deletePlayerDataDialogCard", card.GetComponent<RectTransform>());
        SetField("deletePlayerDataDialogCanvasGroup", card.GetComponent<CanvasGroup>());
        SetField("deletePlayerDataConfirmButton", confirmButton);
        SetField("deletePlayerDataCancelButton", cancelButton);
        SetField("deletePlayerDataBodyText", bodyText);
        SetField("deletePlayerDataStatusText", statusText);
        SetField("deletePlayerDataDeletionOverride", new Func<GameResetResult>(() =>
        {
            deleteCallCount++;
            return nextResult;
        }));

        controllerObject.SetActive(true);
        Invoke("Awake");
        Invoke("OnEnable");
    }

    [TearDown]
    public void TearDown()
    {
        if (previousEventSystem != null)
        {
            EventSystem.current = previousEventSystem;
            previousEventSystem.SetSelectedGameObject(previousSelectedObject);
        }

        if (controllerObject != null)
            UnityEngine.Object.DestroyImmediate(controllerObject);
        if (eventSystemObject != null)
            UnityEngine.Object.DestroyImmediate(eventSystemObject);

        Services.Register<InputHandler>(previousInputHandler);
    }

    [Test]
    public void OpeningSelectsCancelAndEnterSubmittingCancelDoesNotDelete()
    {
        deleteButton.onClick.Invoke();

        Assert.IsTrue(dialogRoot.activeSelf, "The Delete button should open the confirmation overlay.");
        Assert.AreSame(cancelButton.gameObject, eventSystem.currentSelectedGameObject,
            "Cancel must be the selected/default action when the dialog opens.");
        Assert.IsFalse(settingsCardCanvasGroup.interactable, "Background navigation must be disabled while the modal is open.");
        Assert.IsFalse(settingsCardCanvasGroup.blocksRaycasts, "The modal must take pointer input above the settings card.");
        Assert.IsTrue(dialogRoot.GetComponent<Image>().raycastTarget, "The full-screen dim should block background clicks.");

        eventSystem.currentSelectedGameObject.GetComponent<Button>().onClick.Invoke();

        Assert.IsFalse(dialogRoot.activeSelf, "Submitting the default Cancel action should close the dialog.");
        Assert.IsTrue(settingsCardCanvasGroup.interactable, "Closing the modal must restore settings navigation.");
        Assert.AreEqual(0, deleteCallCount,
            "Enter on the default Cancel action must never dispatch data deletion.");
    }

    [Test]
    public void EscapeCancelsOnlyAnOpenConfirmation()
    {
        Invoke("HandleDeletePlayerDataCancelInput", true);
        Assert.AreEqual(0, deleteCallCount,
            "Escape outside the confirmation state must not call deletion.");

        deleteButton.onClick.Invoke();
        Invoke("HandleDeletePlayerDataCancelInput", true);

        Assert.IsFalse(dialogRoot.activeSelf, "Escape should close an open confirmation.");
        Assert.AreEqual(0, deleteCallCount, "Escape must cancel without deleting data.");
    }

    [Test]
    public void ConfirmDispatchesFakeOperationOnlyOnceAndShowsSuccess()
    {
        nextResult = CreateResult(succeeded: true, rollbackSucceeded: true, profileSkipped: false);
        Invoke("ConfirmDeletePlayerData");
        Assert.AreEqual(0, deleteCallCount, "Calling Confirm while the modal is closed must do nothing.");

        deleteButton.onClick.Invoke();
        confirmButton.onClick.Invoke();
        confirmButton.onClick.Invoke();

        Assert.AreEqual(1, deleteCallCount,
            "The fake deletion operation should run once, after explicit confirmation.");
        Assert.IsTrue(dialogRoot.activeSelf, "The centered result card should remain visible during the restart delay.");
        Assert.IsFalse(confirmButton.gameObject.activeSelf);
        Assert.IsFalse(cancelButton.gameObject.activeSelf);
        Assert.IsFalse(bodyText.gameObject.activeSelf);
        Assert.IsTrue(statusText.gameObject.activeSelf);
    }

    [Test]
    public void RollbackSucceededFailureKeepsConfirmationAvailableWithoutSuccessState()
    {
        nextResult = CreateResult(succeeded: false, rollbackSucceeded: true, profileSkipped: false, message: "synthetic safe failure");

        deleteButton.onClick.Invoke();
        confirmButton.onClick.Invoke();

        Assert.AreEqual(1, deleteCallCount);
        Assert.IsTrue(dialogRoot.activeSelf);
        Assert.IsTrue(confirmButton.gameObject.activeSelf, "A safely rolled back failure can be retried or cancelled.");
        Assert.IsTrue(cancelButton.gameObject.activeSelf);
        Assert.IsTrue(statusText.gameObject.activeSelf);
        StringAssert.Contains("synthetic safe failure", statusText.text);
    }

    [Test]
    public void RollbackFailureHidesActionsAndShowsRecoveryState()
    {
        nextResult = CreateResult(succeeded: false, rollbackSucceeded: false, profileSkipped: false, message: "synthetic recovery failure");

        deleteButton.onClick.Invoke();
        confirmButton.onClick.Invoke();

        Assert.AreEqual(1, deleteCallCount);
        Assert.IsTrue(dialogRoot.activeSelf);
        Assert.IsFalse(confirmButton.gameObject.activeSelf);
        Assert.IsFalse(cancelButton.gameObject.activeSelf);
        Assert.IsTrue(statusText.gameObject.activeSelf,
            "An incomplete rollback must show recovery status rather than a success message.");
        StringAssert.Contains("synthetic recovery failure", statusText.text);
    }

    [Test]
    public void SuccessfulDeletionWithUnverifiedProfileShowsPartialResult()
    {
        nextResult = CreateResult(succeeded: true, rollbackSucceeded: true, profileSkipped: true);

        deleteButton.onClick.Invoke();
        confirmButton.onClick.Invoke();

        Assert.AreEqual(1, deleteCallCount);
        Assert.IsTrue(statusText.gameObject.activeSelf);
        Assert.IsFalse(statusText.text.Contains("UI.Settings.DeletePlayerData.Success"),
            "An unverified Steam profile must use the partial-success status, not the generic success branch.");
    }

    private void Invoke(string methodName, params object[] args)
    {
        MethodInfo method = controllerType.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.IsNotNull(method, "Missing SettingsPanelController method: " + methodName);
        method.Invoke(controller, args);
    }

    private void SetField(string name, object value)
    {
        FieldInfo field = controllerType.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, "Missing SettingsPanelController field: " + name);
        field.SetValue(controller, value);
    }

    private static Button CreateButton(string name, Transform parent)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = buttonObject.GetComponent<Image>();
        return button;
    }

    private static TMP_Text CreateText(string name, Transform parent)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        return textObject.GetComponent<TMP_Text>();
    }

    private static GameResetResult CreateResult(bool succeeded, bool rollbackSucceeded, bool profileSkipped, string message = null)
    {
        GameResetResult result = new GameResetResult();
        SetResultProperty(result, "Succeeded", succeeded);
        SetResultProperty(result, "RollbackSucceeded", rollbackSucceeded);
        SetResultProperty(result, "LocalAchievementProfileSkipped", profileSkipped);
        SetResultProperty(result, "Message", message);
        return result;
    }

    private static void SetResultProperty(GameResetResult result, string propertyName, object value)
    {
        PropertyInfo property = typeof(GameResetResult).GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.IsNotNull(property, "Missing GameResetResult property: " + propertyName);
        MethodInfo setter = property.GetSetMethod(true);
        Assert.IsNotNull(setter, "Missing GameResetResult setter: " + propertyName);
        setter.Invoke(result, new[] { value });
    }
}
