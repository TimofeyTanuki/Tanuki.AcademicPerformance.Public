import React, { useState, useEffect, useCallback } from 'react';
import { api } from '../services/api';
import { useAuth } from '../context/AuthContext';

export const RetakesTab = () => {
  const { isStudent, isStaff } = useAuth();
  const [retakes, setRetakes] = useState([]);
  const [loading, setLoading] = useState(true);

  
  const [statusItem, setStatusItem] = useState(null);
  const [statusVal, setStatusVal] = useState(1);
  const [statusComment, setStatusComment] = useState('');

  const loadRetakes = useCallback(async () => {
    setLoading(true);
    try {
      const res = await api.getRetakes();
      if (res.ok) setRetakes(await res.json());
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadRetakes();
  }, [loadRetakes]);

  const handleCancel = async (id) => {
    if (!window.confirm('Отменить заявку на пересдачу?')) return;
    const res = await api.cancelRetake(id);
    if (res.ok) {
      loadRetakes();
    } else {
      const err = await res.json().catch(() => ({}));
      alert(err.error || 'Не удалось отменить запись');
    }
  };

  const handleUpdateStatus = async (e) => {
    e.preventDefault();
    if (!statusItem) return;
    const res = await api.updateRetakeStatus(statusItem.id, statusVal, statusComment);
    if (res.ok) {
      setStatusItem(null);
      loadRetakes();
    } else {
      const err = await res.json().catch(() => ({}));
      alert(err.error || 'Ошибка при смене статуса');
    }
  };

  const renderBadge = (status) => {
    switch (Number(status)) {
      case 0:
        return <span className="text-[11px] bg-amber-50 text-amber-800 border border-amber-200 px-2 py-0.5 rounded font-medium">Ожидает</span>;
      case 1:
        return <span className="text-[11px] bg-emerald-50 text-emerald-800 border border-emerald-200 px-2 py-0.5 rounded font-medium">Подтверждена</span>;
      case 2:
        return <span className="text-[11px] bg-red-50 text-red-800 border border-red-200 px-2 py-0.5 rounded font-medium">Отклонена</span>;
      default:
        return <span className="text-[11px] bg-slate-50 text-slate-600 border border-slate-200 px-2 py-0.5 rounded font-medium">Отменена</span>;
    }
  };

  return (
    <div className="space-y-4">
      <div className="bg-white p-4 rounded-lg border border-slate-200">
        <h2 className="font-bold text-sm text-slate-900">
          {isStudent ? 'Мои записи на пересдачу' : 'Заявки студентов на пересдачу'}
        </h2>
      </div>

      {loading ? (
        <div className="text-center py-8 text-xs text-slate-500">Загрузка...</div>
      ) : retakes.length === 0 ? (
        <div className="bg-white border border-slate-200 rounded-lg p-8 text-center text-xs text-slate-500">
          Заявок нет.
        </div>
      ) : (
        <div className="space-y-2">
          {retakes.map((r) => {
            const date = new Date(r.scheduleTime).toLocaleString('ru-RU');
            return (
              <div
                key={r.id}
                className="bg-white border border-slate-200 rounded-lg p-4 flex flex-col sm:flex-row sm:items-center justify-between gap-3"
              >
                <div className="space-y-1">
                  <div className="flex items-center gap-2">
                    <span className="font-semibold text-sm text-slate-900">{r.subjectName}</span>
                    {renderBadge(r.status)}
                  </div>
                  <div className="text-xs text-slate-600">
                    Дата: <span className="font-medium text-slate-900">{date}</span>
                  </div>
                  {!isStudent && (
                    <div className="text-xs text-slate-500">
                      Студент: {r.userName} ({r.userEmail})
                    </div>
                  )}
                  {(r.studentComment || (r.comment && !r.teacherComment)) && (
                    <div className="text-xs text-slate-700 bg-slate-50 p-2 rounded border border-slate-200">
                      <span className="font-semibold text-slate-600 block text-[11px] mb-0.5">
                        Комментарий студента:
                      </span>
                      {r.studentComment || r.comment}
                    </div>
                  )}
                  {r.teacherComment && (
                    <div className="text-xs text-blue-900 bg-blue-50/60 p-2 rounded border border-blue-200">
                      <span className="font-semibold text-blue-700 block text-[11px] mb-0.5">
                        Комментарий преподавателя:
                      </span>
                      {r.teacherComment}
                    </div>
                  )}
                </div>

                <div className="flex items-center gap-2 self-end sm:self-center">
                  {isStudent && r.status !== 3 && (
                    <button
                      onClick={() => handleCancel(r.id)}
                      className="text-xs text-red-600 hover:bg-red-50 px-2.5 py-1.5 rounded border border-red-200 transition"
                    >
                      Отменить
                    </button>
                  )}
                  {isStaff && r.status !== 3 && (
                    <button
                      onClick={() => {
                        setStatusItem(r);
                        setStatusVal(1);
                        setStatusComment('');
                      }}
                      className="text-xs bg-blue-600 hover:bg-blue-700 text-white font-medium px-3 py-1.5 rounded transition"
                    >
                      Статус
                    </button>
                  )}
                </div>
              </div>
            );
          })}
        </div>
      )}

      {}
      {statusItem && (
        <div className="fixed inset-0 !mt-0 bg-black/40 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-lg p-5 w-full max-w-sm border border-slate-200 shadow-lg space-y-4">
            <h3 className="font-bold text-sm text-slate-900">
              Статус: {statusItem.userName}
            </h3>
            <form onSubmit={handleUpdateStatus} className="space-y-3">
              <div>
                <label className="block text-xs text-slate-600 mb-1">Решение</label>
                <select
                  value={statusVal}
                  onChange={(e) => setStatusVal(Number(e.target.value))}
                  className="w-full border border-slate-300 rounded p-2 text-xs"
                >
                  <option value={1}>Подтвердить</option>
                  <option value={2}>Отклонить</option>
                </select>
              </div>

              <div>
                <label className="block text-xs text-slate-600 mb-1">Комментарий студенту</label>
                <input
                  type="text"
                  value={statusComment}
                  onChange={(e) => setStatusComment(e.target.value)}
                  placeholder="Причина или пояснение..."
                  className="w-full border border-slate-300 rounded p-2 text-xs"
                />
              </div>

              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setStatusItem(null)}
                  className="px-3 py-1.5 text-xs text-slate-600 hover:bg-slate-100 rounded"
                >
                  Отмена
                </button>
                <button
                  type="submit"
                  className="px-3 py-1.5 text-xs bg-blue-600 hover:bg-blue-700 text-white font-medium rounded"
                >
                  Сохранить
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};
