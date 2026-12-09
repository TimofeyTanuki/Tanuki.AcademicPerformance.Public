const API_URL = import.meta.env.VITE_API_URL !== undefined ? import.meta.env.VITE_API_URL : '/api';

const TOKEN_REGEX = /^[A-Za-z0-9-_]+\.[A-Za-z0-9-_]+\.[A-Za-z0-9-_]+$/;

function sanitizeToken(token, pattern = TOKEN_REGEX) {
  if (typeof token !== 'string') return null;
  const trimmed = token.trim();
  return pattern.test(trimmed) ? trimmed : null;
}

export const api = {
  getToken: () => localStorage.getItem('access_token'),
  getRefreshToken: () => localStorage.getItem('refresh_token'),
  setTokens: (access, refresh) => {
    const validAccess = sanitizeToken(access);
    if (validAccess) {
      localStorage.setItem('access_token', validAccess);
    }

    const validRefresh = sanitizeToken(refresh, /^[A-Za-z0-9-_+/=.]+$/);
    if (validRefresh) {
      localStorage.setItem('refresh_token', validRefresh);
    }
  },
  clearTokens: () => {
    localStorage.removeItem('access_token');
    localStorage.removeItem('refresh_token');
    localStorage.removeItem('user_info');
  },

  async request(endpoint, options = {}) {
    const token = this.getToken();
    const headers = {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...options.headers,
    };

    let response;
    try {
      response = await fetch(`${API_URL}${endpoint}`, {
        ...options,
        headers,
      });
    } catch (networkError) {
      console.error(`Сетевая ошибка при запросе ${endpoint}:`, networkError);
      throw new Error(
        `Не удалось соединиться с API (${API_URL}). Проверьте доступность бэкенда.`
      );
    }

    
    if (response.status === 401 && this.getRefreshToken()) {
      try {
        const refreshRes = await fetch(`${API_URL}/authentication/refresh`, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ refreshToken: this.getRefreshToken() }),
        });

        if (refreshRes.ok) {
          const refreshData = await refreshRes.json();
          this.setTokens(refreshData.accessToken);
          headers.Authorization = `Bearer ${refreshData.accessToken}`;

          
          response = await fetch(`${API_URL}${endpoint}`, {
            ...options,
            headers,
          });
        } else {
          this.clearTokens();
          window.location.reload();
          return response;
        }
      } catch (e) {
        this.clearTokens();
        window.location.reload();
        return response;
      }
    }

    return response;
  },

  
  async loginGoogle(idToken) {
    try {
      const res = await fetch(`${API_URL}/authentication/google`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ idToken }),
      });
      return res;
    } catch (networkError) {
      console.error('Сетевая ошибка при обращении к API:', networkError);
      throw new Error(
        `Не удалось подключиться к серверу API (${API_URL}). Проверьте доступность бэкенда.`
      );
    }
  },

  async getMe() {
    return this.request('/authentication/me');
  },

  async revoke() {
    const refreshToken = this.getRefreshToken();
    if (refreshToken) {
      await this.request('/authentication/revoke', {
        method: 'POST',
        body: JSON.stringify({ refreshToken }),
      });
    }
    this.clearTokens();
  },

  
  async getUsers(role = null) {
    const query = role !== null ? `?role=${role}` : '';
    return this.request(`/users${query}`);
  },

  async updateUserRole(userId, role) {
    return this.request(`/users/${userId}/role`, {
      method: 'PATCH',
      body: JSON.stringify({ role: Number(role) }),
    });
  },

  
  async getSubjects() {
    return this.request('/subjects');
  },

  async createSubject(name) {
    return this.request('/subjects', {
      method: 'POST',
      body: JSON.stringify({ name }),
    });
  },

  async updateSubject(id, name) {
    return this.request(`/subjects/${id}`, {
      method: 'PUT',
      body: JSON.stringify({ name }),
    });
  },

  async deleteSubject(id) {
    return this.request(`/subjects/${id}`, {
      method: 'DELETE',
    });
  },

  async assignTeacher(subjectId, teacherId) {
    return this.request(`/subjects/${subjectId}/teachers`, {
      method: 'POST',
      body: JSON.stringify({ teacherId: Number(teacherId) }),
    });
  },

  async unassignTeacher(subjectId, teacherId) {
    return this.request(`/subjects/${subjectId}/teachers/${teacherId}`, {
      method: 'DELETE',
    });
  },

  async assignStudent(subjectId, userId) {
    return this.request(`/subjects/${subjectId}/students`, {
      method: 'POST',
      body: JSON.stringify({ userId: Number(userId) }),
    });
  },

  async unassignStudent(subjectId, studentId) {
    return this.request(`/subjects/${subjectId}/students/${studentId}`, {
      method: 'DELETE',
    });
  },

  
  async getLessons(subjectId = null) {
    const query = subjectId ? `?subjectId=${subjectId}` : '';
    return this.request(`/lessons${query}`);
  },

  async createLesson(subjectId, isDebtful = false, createdAt = null) {
    return this.request('/lessons', {
      method: 'POST',
      body: JSON.stringify({
        subjectId: Number(subjectId),
        isDebtful,
        ...(createdAt ? { createdAt } : {}),
      }),
    });
  },

  async updateLesson(lessonId, isDebtful) {
    return this.request(`/lessons/${lessonId}`, {
      method: 'PATCH',
      body: JSON.stringify({ isDebtful }),
    });
  },

  async deleteLesson(lessonId) {
    return this.request(`/lessons/${lessonId}`, {
      method: 'DELETE',
    });
  },

  async setGrade(lessonId, studentId, value) {
    return this.request(`/lessons/${lessonId}/grades`, {
      method: 'PUT',
      body: JSON.stringify({ studentId: Number(studentId), value: Number(value) }),
    });
  },

  
  async getSchedules(subjectId = null) {
    const query = subjectId ? `?subjectId=${subjectId}` : '';
    return this.request(`/schedules${query}`);
  },

  async createSchedule(subjectId, time, capacity) {
    return this.request('/schedules', {
      method: 'POST',
      body: JSON.stringify({ subjectId: Number(subjectId), time, capacity: Number(capacity) }),
    });
  },

  async deleteSchedule(id) {
    return this.request(`/schedules/${id}`, {
      method: 'DELETE',
    });
  },

  
  async getDebts(subjectId = null, status = null) {
    const params = new URLSearchParams();
    if (subjectId) params.append('subjectId', subjectId);
    if (status !== null) params.append('status', status);
    const query = params.toString() ? `?${params.toString()}` : '';
    return this.request(`/debts${query}`);
  },

  async getRetakes(scheduleId = null, status = null) {
    const params = new URLSearchParams();
    if (scheduleId) params.append('scheduleId', scheduleId);
    if (status !== null) params.append('status', status);
    const query = params.toString() ? `?${params.toString()}` : '';
    return this.request(`/debts/retakes${query}`);
  },

  async createRetake(debtId, scheduleId, comment = '') {
    return this.request('/debts/retakes', {
      method: 'POST',
      body: JSON.stringify({
        debtId: Number(debtId),
        scheduleId: Number(scheduleId),
        studentComment: comment || null,
        comment: comment || null,
      }),
    });
  },

  async updateRetakeStatus(retakeId, status, comment = '') {
    return this.request(`/debts/retakes/${retakeId}/status`, {
      method: 'PATCH',
      body: JSON.stringify({
        status: Number(status),
        teacherComment: comment || null,
        comment: comment || null,
      }),
    });
  },

  async cancelRetake(retakeId) {
    return this.request(`/debts/retakes/${retakeId}`, {
      method: 'DELETE',
    });
  },

  
  async getChatHistory() {
    return this.request('/support/chat');
  },

  async sendChatMessage(text) {
    return this.request('/support/chat', {
      method: 'POST',
      body: JSON.stringify({ text }),
    });
  },
};
