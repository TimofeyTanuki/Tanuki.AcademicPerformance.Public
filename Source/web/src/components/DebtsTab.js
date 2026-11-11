import React, { useState, useEffect, useCallback } from 'react';
import { api } from '../services/api';
import { useAuth } from '../context/AuthContext';

export const DebtsTab = ({ onNavigateToRetakes }) => {
  const { isStudent } = useAuth();
  const [debts, setDebts] = useState([]);
  const [subjects, setSubjects] = useState([]);
  const [filterSubject, setFilterSubject] = useState('');
  const [loading, setLoading] = useState(true);

  
  const [bookingDebt, setBookingDebt] = useState(null);
  const [schedules, setSchedules] = useState([]);
  const [selectedScheduleId, setSelectedScheduleId] = useState('');
  const [comment, setComment] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const loadData = useCallback(async () => {
    setLoading(true);
    try {
      const [dRes, sRes] = await Promise.all([
        api.getDebts(filterSubject || null),
        api.getSubjects(),
      ]);
      if (dRes.ok) {
        const d = await dRes.json();
        setDebts(d.debts || []);
      }
      if (sRes.ok) setSubjects(await sRes.json());
    } finally {
      setLoading(false);
    }
  }, [filterSubject]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const openBooking = async (debt) => {
    setBookingDebt(debt);
    setSelectedScheduleId('');
    setComment('');
    const res = await api.getSchedules(debt.subjectId);
    if (res.ok) setSchedules(await res.json());
  };

  const handleBook = async (e) => {
    e.preventDefault();
    if (!bookingDebt || !selectedScheduleId) return;
    setSubmitting(true);
    try {
      const res = await api.createRetake(bookingDebt.id, selectedScheduleId, comment);
      if (res.ok) {
        alert('Вы успешно записались на пересдачу!');
        setBookingDebt(null);
        if (onNavigateToRetakes) onNavigateToRetakes();
      } else {
        const err = await res.json().catch(() => ({}));
        alert(err.error || 'Не удалось записаться');
      }
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="space-y-4">
      {}
      <div className="flex items-center justify-between bg-white p-4 rounded-lg border border-slate-200">
        <h2 className="font-bold text-sm text-slate-900">
          {isStudent ? 'Мои академические задолженности' : 'Список задолженностей студентов'}
        </h2>
        <select
          value={filterSubject}
          onChange={(e) => setFilterSubject(e.target.value)}
          className="border border-slate-300 rounded px-2.5 py-1.5 text-xs bg-white text-slate-700"
        >
          <option value="">Все предметы</option>
          {subjects.map((s) => (
            <option key={s.id} value={s.id}>{s.name}</option>
          ))}
        </select>
      </div>

      {}
      {loading ? (
        <div className="text-center py-8 text-xs text-slate-500">Загрузка...</div>
      ) : debts.length === 0 ? (
        <div className="bg-white border border-slate-200 rounded-lg p-8 text-center text-xs text-slate-500">
          Задолженностей не найдено.
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
          {debts.map((d) => (
            <div
              key={`${d.id}-${d.studentId}`}
              className="bg-white border border-slate-200 rounded-lg p-4 flex flex-col justify-between"
            >
              <div className="space-y-1">
                <div className="flex justify-between items-start">
                  <span className="font-semibold text-sm text-slate-900">{d.subjectName}</span>
                  <span className="text-[11px] bg-red-50 text-red-700 border border-red-200 px-2 py-0.5 rounded font-medium">
                    {d.currentGrade ? `Оценка: ${d.currentGrade}` : 'Не аттестован'}
                  </span>
                </div>
                {!isStudent && (
                  <p className="text-xs text-slate-600">Студент: {d.studentName}</p>
                )}
                <p className="text-xs text-slate-600">
                  Занятие от: <span className="font-medium text-slate-800">{new Date(d.createdAt).toLocaleString('ru-RU')}</span>
                </p>
              </div>

              {isStudent && (
                <div className="pt-3 mt-3 border-t border-slate-100 flex justify-end">
                  <button
                    onClick={() => openBooking(d)}
                    className="text-xs bg-blue-600 hover:bg-blue-700 text-white font-medium px-3 py-1.5 rounded transition"
                  >
                    Записаться на пересдачу
                  </button>
                </div>
              )}
            </div>
          ))}
        </div>
      )}

      {}
      {bookingDebt && (
        <div className="fixed inset-0 !mt-0 bg-black/40 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-lg p-5 w-full max-w-sm border border-slate-200 shadow-lg space-y-4">
            <div className="space-y-1">
              <h3 className="font-bold text-sm text-slate-900">
                Запись на пересдачу
              </h3>
              <p className="text-xs text-slate-600">
                Дисциплина: <strong className="text-slate-800">{bookingDebt.subjectName}</strong>
              </p>
              <p className="text-xs text-slate-500">
                Занятие от: {new Date(bookingDebt.createdAt).toLocaleString('ru-RU')}
              </p>
            </div>

            <form onSubmit={handleBook} className="space-y-3">
              <div>
                <label className="block text-xs text-slate-600 mb-1">Доступная дата:</label>
                {schedules.length === 0 ? (
                  <p className="text-xs text-slate-500 italic">Нет доступных дат в расписании</p>
                ) : (
                  <select
                    value={selectedScheduleId}
                    onChange={(e) => setSelectedScheduleId(e.target.value)}
                    required
                    className="w-full border border-slate-300 rounded p-2 text-xs"
                  >
                    <option value="">-- Выберите дату --</option>
                    {schedules.map((sc) => {
                      const d = new Date(sc.time).toLocaleString('ru-RU');
                      return (
                        <option key={sc.id} value={sc.id} disabled={sc.remainingCapacity <= 0}>
                          {d} (мест: {sc.remainingCapacity}/{sc.capacity})
                        </option>
                      );
                    })}
                  </select>
                )}
              </div>

              <div>
                <label className="block text-xs text-slate-600 mb-1">Комментарий студента (необязательно):</label>
                <input
                  type="text"
                  value={comment}
                  onChange={(e) => setComment(e.target.value)}
                  placeholder="Тема, лабораторная работа или вопрос..."
                  className="w-full border border-slate-300 rounded p-2 text-xs"
                />
              </div>

              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setBookingDebt(null)}
                  className="px-3 py-1.5 text-xs text-slate-600 hover:bg-slate-100 rounded"
                >
                  Отмена
                </button>
                <button
                  type="submit"
                  disabled={!selectedScheduleId || submitting}
                  className="px-3 py-1.5 text-xs bg-blue-600 hover:bg-blue-700 disabled:opacity-50 text-white font-medium rounded"
                >
                  {submitting ? 'Запись...' : 'Подтвердить'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};
