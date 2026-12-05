using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class SimpleLLMChat : MonoBehaviour
{
    private const string OpenCodeChatUrl =
        "https://opencode.ai/inference/openai/v1/chat/completions";

    private const string OpenCodeApiKeyEnv = "OPENCODE_API_KEY";

    [Header("OpenCode API")]
    [Tooltip("OpenAI-совместимый endpoint OpenCode.")]
    [SerializeField]
    private string apiUrl = OpenCodeChatUrl;

    [Tooltip("Ключ oc_sk_... из https://opencode.ai/console. Для локального теста.")]
    [SerializeField]
    private string apiKey = "";

    [Tooltip("ID модели OpenCode.")]
    [SerializeField]
    private string model = "big-pickle";

    [Tooltip("Сколько последних сообщений диалога отправлять в API.")]
    [SerializeField, Min(2)]
    private int maxHistoryMessages = 12;

    [Header("UI")]
    [SerializeField] private TMP_InputField questionInput;
    [SerializeField] private TMP_Text answerText;
    [SerializeField] private Button sendButton;

    [Header("Персонаж")]
    [TextArea(3, 8)]
    [SerializeField]
    private string systemPrompt =
        "Ты дружелюбный житель деревни. Отвечай кратко, по-русски, от первого лица.";

    [SerializeField] private Animator animator;
    [SerializeField] private string talkingBool = "IsTalking";

    private readonly List<ChatMessage> history = new List<ChatMessage>();
    private bool waiting;

    [Serializable]
    private class ChatMessage
    {
        public string role;
        public string content;
    }

    [Serializable]
    private class ChatRequest
    {
        public string model;
        public List<ChatMessage> messages;
        public double temperature = 0.7;
        public bool stream = false;
    }

    [Serializable]
    private class ChatResponse
    {
        public Choice[] choices;
    }

    [Serializable]
    private class Choice
    {
        public ChatMessage message;
    }

    [Serializable]
    private class ApiErrorResponse
    {
        public ApiError error;
    }

    [Serializable]
    private class ApiError
    {
        public string message;
        public string type;
        public string code;
    }

    private void Awake()
    {
        if (sendButton != null)
            sendButton.onClick.AddListener(Ask);
    }

    public void Ask()
    {
        if (waiting)
            return;

        if (answerText == null)
        {
            Debug.LogError("SimpleLLMChat: не назначен answerText.", this);
            return;
        }

        string question = questionInput != null ? questionInput.text.Trim() : "";

        if (string.IsNullOrEmpty(question))
            return;

        if (questionInput != null)
            questionInput.text = "";

        StartCoroutine(AskRoutine(question));
    }

    private IEnumerator AskRoutine(string question)
    {
        waiting = true;
        SetTalking(true);
        SetAnswer("Думаю...");

        string key = GetApiKey();

        if (string.IsNullOrWhiteSpace(key))
        {
            SetAnswer(
                "Не задан API-ключ OpenCode.\n" +
                "Создайте ключ на https://opencode.ai/console " +
                "(Account → Personal API keys) и вставьте его в поле Api Key."
            );
            Finish();
            yield break;
        }

        if (string.IsNullOrWhiteSpace(apiUrl) || string.IsNullOrWhiteSpace(model))
        {
            SetAnswer("В инспекторе не задан Api Url или Model.");
            Finish();
            yield break;
        }

        history.Add(new ChatMessage { role = "user", content = question });
        TrimHistory();

        var messages = new List<ChatMessage>();

        if (!string.IsNullOrWhiteSpace(systemPrompt))
            messages.Add(new ChatMessage { role = "system", content = systemPrompt });

        messages.AddRange(history);

        var payload = new ChatRequest
        {
            model = model.Trim(),
            messages = messages,
            temperature = 0.7,
            stream = false
        };

        byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));

        using (var request = new UnityWebRequest(apiUrl.Trim(), UnityWebRequest.kHttpVerbPOST))
        {
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + key);

            yield return request.SendWebRequest();

            string responseText = request.downloadHandler != null
                ? request.downloadHandler.text
                : string.Empty;

            if (request.result != UnityWebRequest.Result.Success)
            {
                RemoveLastUserMessage();
                SetAnswer(BuildErrorMessage(request.responseCode, request.error, responseText));
                Finish();
                yield break;
            }

            ChatResponse response = null;

            try
            {
                response = JsonUtility.FromJson<ChatResponse>(responseText);
            }
            catch (Exception e)
            {
                RemoveLastUserMessage();
                SetAnswer("Не удалось разобрать ответ API: " + e.Message);
                Finish();
                yield break;
            }

            if (response == null ||
                response.choices == null ||
                response.choices.Length == 0 ||
                response.choices[0] == null ||
                response.choices[0].message == null)
            {
                RemoveLastUserMessage();
                SetAnswer("API вернул пустой ответ.\n" + Truncate(responseText));
                Finish();
                yield break;
            }

            string answer = response.choices[0].message.content;

            if (string.IsNullOrWhiteSpace(answer))
            {
                RemoveLastUserMessage();
                SetAnswer("API вернул ответ без текста.\n" + Truncate(responseText));
                Finish();
                yield break;
            }

            answer = answer.Trim();
            history.Add(new ChatMessage { role = "assistant", content = answer });
            TrimHistory();
            SetAnswer(answer);
        }

        Finish();
    }

    private string GetApiKey()
    {
        if (!string.IsNullOrWhiteSpace(apiKey))
            return apiKey.Trim();

        string environmentKey = Environment.GetEnvironmentVariable(OpenCodeApiKeyEnv);
        return string.IsNullOrWhiteSpace(environmentKey) ? "" : environmentKey.Trim();
    }

    private void TrimHistory()
    {
        int limit = Mathf.Max(2, maxHistoryMessages);

        while (history.Count > limit)
            history.RemoveAt(0);

        // Диалог лучше начинать с сообщения пользователя.
        while (history.Count > 0 && history[0].role == "assistant")
            history.RemoveAt(0);
    }

    private void RemoveLastUserMessage()
    {
        if (history.Count == 0)
            return;

        int lastIndex = history.Count - 1;

        if (history[lastIndex].role == "user")
            history.RemoveAt(lastIndex);
    }

    private string BuildErrorMessage(long statusCode, string transportError, string responseText)
    {
        var message = new StringBuilder();
        message.Append("Ошибка API");

        if (statusCode > 0)
            message.Append(" (").Append(statusCode).Append(')');

        if (!string.IsNullOrWhiteSpace(transportError))
            message.Append(": ").Append(transportError);

        string apiMessage = TryGetApiErrorMessage(responseText);

        if (!string.IsNullOrWhiteSpace(apiMessage))
            message.Append('\n').Append(apiMessage);

        if (statusCode == 401)
        {
            message.Append(
                "\nПроверьте API-ключ: он должен начинаться с oc_sk_ и быть активным."
            );
        }
        else if (statusCode == 403)
        {
            message.Append(
                "\nДоступ запрещён. Проверьте права ключа (Models → Request)."
            );

            if (string.Equals(model.Trim(), "big-pickle", StringComparison.OrdinalIgnoreCase))
            {
                message.Append(
                    "\nBig Pickle — бесплатная модель. По документации OpenCode " +
                    "бесплатные модели доступны только внутри OpenCode, " +
                    "а сторонние клиенты могут получать 403. " +
                    "Для Unity используйте платную модель или Go-подписку."
                );
            }
        }
        else if (statusCode == 429)
        {
            message.Append("\nСлишком много запросов. Подождите и попробуйте снова.");
        }
        else if (statusCode == 404)
        {
            message.Append(
                "\nПроверьте Api Url. Для OpenCode: " + OpenCodeChatUrl
            );
        }

        if (statusCode >= 400 &&
            string.IsNullOrWhiteSpace(apiMessage) &&
            !string.IsNullOrWhiteSpace(responseText))
        {
            message.Append('\n').Append(Truncate(responseText));
        }

        return message.ToString();
    }

    private static string TryGetApiErrorMessage(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
            return null;

        try
        {
            var response = JsonUtility.FromJson<ApiErrorResponse>(responseText);

            if (response != null && response.error != null)
                return response.error.message;
        }
        catch (Exception)
        {
            // Тело ошибки может быть не JSON — покажем его ниже.
        }

        return null;
    }

    private static string Truncate(string text, int maxLength = 1200)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            return text;

        return text.Substring(0, maxLength) + "...";
    }

    private void SetAnswer(string text)
    {
        if (answerText != null)
            answerText.text = text;
    }

    private void SetTalking(bool value)
    {
        if (animator != null)
            animator.SetBool(talkingBool, value);
    }

    private void Finish()
    {
        waiting = false;
        SetTalking(false);
    }
}
