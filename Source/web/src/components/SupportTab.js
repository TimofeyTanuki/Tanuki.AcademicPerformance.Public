import React, { useState } from 'react';
import { api } from '../services/api';
import { Send } from 'lucide-react';

export const SupportTab = () => {
  const [messages, setMessages] = useState([
    {
      id: 1,
      sender: 'bot',
      text: 'Здравствуйте! Задайте вопрос о пересдачах, правилах ликвидации задолженностей или расписании.',
    },
  ]);
  const [text, setText] = useState('');
  const [sending, setSending] = useState(false);

  const handleSend = async (e) => {
    e?.preventDefault();
    const query = text.trim();
    if (!query || sending) return;

    setMessages((prev) => [...prev, { id: Date.now(), sender: 'user', text: query }]);
    setText('');
    setSending(true);

    try {
      const res = await api.sendChatMessage(query);
      if (res.ok) {
        const data = await res.json();
        setMessages((prev) => [...prev, { id: Date.now() + 1, sender: 'bot', text: data.response }]);
      } else if (res.status === 501) {
        setMessages((prev) => [
          ...prev,
          {
            id: Date.now() + 1,
            sender: 'bot',
            text: 'Интеграция с ИИ агентом временно недоступна (501 Not Implemented).',
          },
        ]);
      } else {
        setMessages((prev) => [...prev, { id: Date.now() + 1, sender: 'bot', text: 'Ошибка получения ответа.' }]);
      }
    } catch {
      setMessages((prev) => [...prev, { id: Date.now() + 1, sender: 'bot', text: 'Сетевая ошибка.' }]);
    } finally {
      setSending(false);
    }
  };

  return (
    <div className="max-w-2xl mx-auto space-y-4">
      <div className="bg-white p-4 rounded-lg border border-slate-200">
        <h2 className="font-bold text-sm text-slate-900">Помощник по пересдачам</h2>
      </div>

      <div className="bg-white border border-slate-200 rounded-lg flex flex-col h-[460px]">
        <div className="flex-1 p-4 overflow-y-auto space-y-3">
          {messages.map((m) => (
            <div
              key={m.id}
              className={`flex ${m.sender === 'user' ? 'justify-end' : 'justify-start'}`}
            >
              <div
                className={`max-w-[80%] rounded-lg px-3 py-2 text-xs leading-relaxed ${
                  m.sender === 'user'
                    ? 'bg-blue-600 text-white'
                    : 'bg-slate-100 text-slate-800'
                }`}
              >
                {m.text}
              </div>
            </div>
          ))}
          {sending && (
            <div className="text-xs text-slate-400 italic">Помощник печатает ответ...</div>
          )}
        </div>

        <form onSubmit={handleSend} className="p-3 border-t border-slate-200 flex gap-2">
          <input
            type="text"
            value={text}
            onChange={(e) => setText(e.target.value)}
            placeholder="Ваш вопрос..."
            className="flex-1 border border-slate-300 rounded px-3 py-2 text-xs"
          />
          <button
            type="submit"
            disabled={!text.trim() || sending}
            className="bg-blue-600 hover:bg-blue-700 disabled:opacity-50 text-white px-3 py-2 rounded text-xs"
          >
            <Send className="w-4 h-4" />
          </button>
        </form>
      </div>
    </div>
  );
};
