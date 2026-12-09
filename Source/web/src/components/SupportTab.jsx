import React, { useEffect, useRef, useState } from 'react';
import { api } from '../services/api';
import { Send } from 'lucide-react';

const MAX_USER_MESSAGE_LENGTH = 256;
const PENDING_TIMEOUT_MS = 120_000;
const POLL_INTERVAL_MS = 2_500;

const WELCOME_MESSAGE = {
  id: 'welcome',
  sender: 'bot',
  text: 'Здравствуйте! Я могу подсказать наличие ваших академических задолженностей и перечислить их.',
  createdAt: null,
};

function formatTime(isoString) {
  if (!isoString) return '';
  const date = new Date(isoString);
  if (Number.isNaN(date.getTime())) return '';
  return date.toLocaleString('ru-RU', {
    day: '2-digit',
    month: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
  });
}

function isAwaitingAssistant(loadedMessages) {
  if (!loadedMessages || loadedMessages.length === 0) return false;
  const last = loadedMessages[loadedMessages.length - 1];
  if (last.sender !== 'user' || !last.createdAt) return false;
  const elapsed = Date.now() - new Date(last.createdAt).getTime();
  return elapsed >= 0 && elapsed < PENDING_TIMEOUT_MS;
}

export const SupportTab = () => {
  const [messages, setMessages] = useState([WELCOME_MESSAGE]);
  const [text, setText] = useState('');
  const [loading, setLoading] = useState(true);
  const [sending, setSending] = useState(false);
  const [awaitingReply, setAwaitingReply] = useState(false);
  const [error, setError] = useState('');
  const messagesEndRef = useRef(null);

  const applyHistoryData = (data) => {
    if (Array.isArray(data) && data.length > 0) {
      const mapped = data.map((m) => ({
        id: m.id,
        sender: m.isAssistant ? 'bot' : 'user',
        text: m.text,
        createdAt: m.createdAt,
      }));
      setMessages(mapped);
      setAwaitingReply(isAwaitingAssistant(mapped));
    } else {
      setMessages([WELCOME_MESSAGE]);
      setAwaitingReply(false);
    }
  };

  const loadHistory = async () => {
    setLoading(true);
    setError('');
    try {
      const res = await api.getChatHistory();
      if (res.ok) {
        const data = await res.json();
        applyHistoryData(data);
      } else {
        setError('Не удалось загрузить историю чата.');
      }
    } catch {
      setError('Сетевая ошибка при загрузке истории чата.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadHistory();
  }, []);

  useEffect(() => {
    if (!awaitingReply || sending) return;

    const timer = setInterval(async () => {
      try {
        const res = await api.getChatHistory();
        if (res.ok) {
          const data = await res.json();
          applyHistoryData(data);
        }
      } catch {
      }
    }, POLL_INTERVAL_MS);

    return () => clearInterval(timer);
  }, [awaitingReply, sending]);

  useEffect(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages, sending, awaitingReply]);

  const isTyping = sending || awaitingReply;

  const handleSend = async (e) => {
    e?.preventDefault();
    const query = text.trim();
    if (!query || query.length > MAX_USER_MESSAGE_LENGTH || isTyping) return;

    setError('');
    const tempId = `temp-${Date.now()}`;
    const optimisticMessage = {
      id: tempId,
      sender: 'user',
      text: query,
      createdAt: new Date().toISOString(),
    };

    setMessages((prev) => [
      ...prev.filter((m) => m.id !== 'welcome'),
      optimisticMessage,
    ]);
    setText('');
    setSending(true);

    try {
      const res = await api.sendChatMessage(query);
      if (res.ok) {
        const data = await res.json();
        setMessages((prev) => [
          ...prev,
          {
            id: `bot-${Date.now()}`,
            sender: 'bot',
            text: data.response,
            createdAt: new Date().toISOString(),
          },
        ]);
        setAwaitingReply(false);
      } else if (res.status === 409) {
        setMessages((prev) => prev.filter((m) => m.id !== tempId));
        setText(query);
        setAwaitingReply(true);
      } else {
        let errorMessage = 'Ошибка получения ответа.';
        try {
          const errData = await res.json();
          if (errData?.error) errorMessage = errData.error;
        } catch {
        }
        setError(errorMessage);
      }
    } catch {
      setError('Сетевая ошибка при обращении к серверу.');
    } finally {
      setSending(false);
    }
  };

  const trimmedLength = text.trim().length;

  return (
    <div className="w-full space-y-4">
      <div className="bg-white p-4 rounded-lg border border-slate-200">
        <h2 className="font-bold text-sm text-slate-900">Помощник</h2>
      </div>

      <div className="bg-white border border-slate-200 rounded-lg flex flex-col overflow-hidden h-[calc(100vh-14rem)] min-h-[420px]">
        <div className="flex-1 min-h-0 p-4 overflow-y-auto space-y-3">
          {loading ? (
            <div className="text-xs text-slate-400 italic">Загрузка истории чата...</div>
          ) : (
            messages.map((m) => (
              <div
                key={m.id}
                className={`flex ${m.sender === 'user' ? 'justify-end' : 'justify-start'}`}
              >
                <div
                  className={`max-w-[75%] rounded-lg px-3.5 py-2.5 text-sm leading-relaxed whitespace-pre-wrap break-words ${
                    m.sender === 'user'
                      ? 'bg-blue-600 text-white'
                      : 'bg-slate-100 text-slate-800'
                  }`}
                >
                  <div>{m.text}</div>
                  {m.createdAt && (
                    <div
                      className={`mt-1 text-[10px] ${
                        m.sender === 'user' ? 'text-blue-100 text-right' : 'text-slate-400'
                      }`}
                    >
                      {formatTime(m.createdAt)}
                    </div>
                  )}
                </div>
              </div>
            ))
          )}
          {isTyping && (
            <div className="text-xs text-slate-400 italic">Помощник печатает ответ...</div>
          )}
          <div ref={messagesEndRef} />
        </div>

        {error && (
          <div className="shrink-0 px-4 py-2 bg-red-50 border-t border-red-200 text-xs text-red-700">
            {error}
          </div>
        )}

        <form onSubmit={handleSend} className="shrink-0 p-3 border-t border-slate-200 space-y-1.5">
          <div className="flex gap-2">
            <input
              type="text"
              value={text}
              maxLength={MAX_USER_MESSAGE_LENGTH}
              onChange={(e) => setText(e.target.value)}
              placeholder="Ваш вопрос по учёбе или долгам..."
              disabled={loading || isTyping}
              className="flex-1 border border-slate-300 rounded px-3 py-2 text-sm disabled:bg-slate-50"
            />
            <button
              type="submit"
              disabled={!trimmedLength || trimmedLength > MAX_USER_MESSAGE_LENGTH || isTyping || loading}
              className="bg-blue-600 hover:bg-blue-700 disabled:opacity-50 text-white px-4 py-2 rounded text-sm flex items-center justify-center"
            >
              <Send className="w-4 h-4" />
            </button>
          </div>
          <div className="flex justify-end text-[11px] text-slate-400">
            {text.length}/{MAX_USER_MESSAGE_LENGTH}
          </div>
        </form>
      </div>
    </div>
  );
};
