// Thin wrapper around fetch for the DailyTasks API.
window.api = (function () {
    function request(method, url, body) {
        return fetch(url, {
            method: method,
            headers: body ? { 'Content-Type': 'application/json' } : {},
            body: body ? JSON.stringify(body) : undefined
        }).then(function (res) {
            if (!res.ok) {
                return res.text().then(function (text) {
                    throw new Error('HTTP ' + res.status + (text ? ': ' + text : ''));
                });
            }
            return res.status === 204 ? null : res.json();
        });
    }

    return {
        getToday: function (dateKey) {
            return request('GET', '/api/tasks/today?date=' + dateKey);
        },
        createTask: function (task) {
            return request('POST', '/api/tasks', task);
        },
        updateTask: function (id, task) {
            return request('PUT', '/api/tasks/' + id, task);
        },
        deleteTask: function (id) {
            return request('DELETE', '/api/tasks/' + id);
        },
        setCompletion: function (id, dateKey, completed) {
            return request('PUT', '/api/tasks/' + id + '/completion', { date: dateKey, completed: completed });
        },
        getHistory: function (queryString) {
            return request('GET', '/api/history' + (queryString || ''));
        },
        getCalendar: function (year, month) {
            return request('GET', '/api/calendar?year=' + year + '&month=' + month);
        },
        getTags: function () {
            return request('GET', '/api/tags');
        }
    };
})();
