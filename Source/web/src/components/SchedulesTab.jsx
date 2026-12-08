import React, { useState, useEffect, useCallback } from 'react';
import { api } from '../services/api';
import { useAuth } from '../context/AuthContext';
import { Plus, Trash2 } from 'lucide-react';

export const SchedulesTab = () => {
  const { isStaff } = useAuth();
  const [schedules, setSchedules] = useState([]);
  const [subjects, setSubjects] = useState([]);
  const [loading, setLoading] = useState(true);

  
  const [showAddModal, setShowAddModal] = useState(false);
  const [subjectId, setSubjectId] = useState('');
  const [time, setTime] = useState('');
  const [capacity, setCapacity] = useState(15);

  const loadData = useCallback(async () => {
    setLoading(true);
    try {
      const [scRes, sRes] = await Promise.all([
        api.getSchedules(),
        api.getSubjects(),
      ]);
      if (scRes.ok) setSchedules(await scRes.json());
      if (sRes.ok) {
        const sData = await sRes.json();
        setSubjects(sData);
        if (sData.length > 0 && !subjectId) setSubjectId(sData[0].id);
      }
    } finally {
      setLoading(false);
    }
  }, [subjectId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleCreate = async (e) => {
    e.preventDefault();
    if (!subjectId || !time) return;
    const isoTime = new Date(time).toISOString();
    const res = await api.createSchedule(subjectId, isoTime, capacity);
    if (res.ok) {
      setShowAddModal(false);
      setTime('');
      loadData();
    } else {
      const err = await res.json().catch(() => ({}));
      alert(err.error || 'Ошибка при добавлении даты');
    }
  };

  const handleDelete = async (id) => {
    if (!window.confirm('Удалить эту дату пересдачи?')) return;
    const res = await api.deleteSchedule(id);
    if (res.ok) loadData();
  };

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between bg-white p-4 rounded-lg border border-slate-200">
        <h2 className="font-bold text-sm text-slate-900">Расписание пересдач</h2>
        {isStaff && (
          <button
            onClick={() => setShowAddModal(true)}
            className="flex items-center gap-1.5 bg-blue-600 hover:bg-blue-700 text-white text-xs font-medium px-3 py-1.5 rounded transition"
          >
            <Plus className="w-3.5 h-3.5" />
            <span>Назначить дату</span>
          </button>
        )}
      </div>

      {loading ? (
        <div className="text-center py-8 text-xs text-slate-500">Загрузка...</div>
      ) : schedules.length === 0 ? (
        <div className="bg-white border border-slate-200 rounded-lg p-8 text-center text-xs text-slate-500">
          Дат пересдач не назначено.
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
          {schedules.map((sc) => {
            const date = new Date(sc.time).toLocaleString('ru-RU');
            return (
              <div
                key={sc.id}
                className="bg-white border border-slate-200 rounded-lg p-4 flex flex-col justify-between"
              >
                <div className="space-y-1">
                  <div className="flex justify-between items-start">
                    <span className="font-semibold text-sm text-slate-900">{sc.subjectName}</span>
                    {isStaff && (
                      <button
                        onClick={() => handleDelete(sc.id)}
                        className="text-slate-400 hover:text-red-600 p-1"
                        title="Удалить"
                      >
                        <Trash2 className="w-4 h-4" />
                      </button>
                    )}
                  </div>
                  <div className="text-xs text-slate-700 font-medium">{date}</div>
                  <div className="text-xs text-slate-500 pt-1">
                    Свободно: <span className="font-semibold text-slate-800">{sc.remainingCapacity}</span> из {sc.capacity}
                  </div>
                </div>
              </div>
            );
          })}
        </div>
      )}

      {showAddModal && (
        <div className="fixed inset-0 !mt-0 bg-black/40 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-lg p-5 w-full max-w-sm border border-slate-200 shadow-lg space-y-4">
            <h3 className="font-bold text-sm text-slate-900">Новая дата пересдачи</h3>
            <form onSubmit={handleCreate} className="space-y-3">
              <div>
                <label className="block text-xs text-slate-600 mb-1">Предмет</label>
                <select
                  value={subjectId}
                  onChange={(e) => setSubjectId(e.target.value)}
                  className="w-full border border-slate-300 rounded p-2 text-xs"
                >
                  {subjects.map((s) => (
                    <option key={s.id} value={s.id}>{s.name}</option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-xs text-slate-600 mb-1">Дата и время</label>
                <input
                  type="datetime-local"
                  required
                  value={time}
                  onChange={(e) => setTime(e.target.value)}
                  className="w-full border border-slate-300 rounded p-2 text-xs"
                />
              </div>

              <div>
                <label className="block text-xs text-slate-600 mb-1">Количество мест</label>
                <input
                  type="number"
                  min={1}
                  max={200}
                  required
                  value={capacity}
                  onChange={(e) => setCapacity(e.target.value)}
                  className="w-full border border-slate-300 rounded p-2 text-xs"
                />
              </div>

              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowAddModal(false)}
                  className="px-3 py-1.5 text-xs text-slate-600 hover:bg-slate-100 rounded"
                >
                  Отмена
                </button>
                <button
                  type="submit"
                  className="px-3 py-1.5 text-xs bg-blue-600 hover:bg-blue-700 text-white font-medium rounded"
                >
                  Создать
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};
