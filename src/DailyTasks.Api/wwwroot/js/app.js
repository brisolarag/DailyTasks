// ---------- date helpers ----------

function pad(n) { return n < 10 ? '0' + n : '' + n; }

// Local YYYY-MM-DD (never use toISOString here: it would shift the day by the UTC offset).
function toDateKey(date) {
    return date.getFullYear() + '-' + pad(date.getMonth() + 1) + '-' + pad(date.getDate());
}

// Parse "2026-06-18" into a local Date (avoids UTC parsing of the string form).
function parseDateKey(key) {
    var p = key.split('-');
    return new Date(parseInt(p[0], 10), parseInt(p[1], 10) - 1, parseInt(p[2], 10));
}

// datetime-local input value: "YYYY-MM-DDTHH:mm"
function toLocalInput(date) {
    return toDateKey(date) + 'T' + pad(date.getHours()) + ':' + pad(date.getMinutes());
}

function capitalize(s) { return s ? s.charAt(0).toUpperCase() + s.slice(1) : s; }

window.fmt = {
    fullDate: function (date) {
        return date.toLocaleDateString('pt-BR', { day: 'numeric', month: 'long', year: 'numeric' });
    },
    weekday: function (date) {
        return date.toLocaleDateString('pt-BR', { weekday: 'long' });
    },
    time: function (iso) {
        if (!iso) return '';
        return new Date(iso).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
    },
    dayHeader: function (key) {
        var d = parseDateKey(key);
        return capitalize(d.toLocaleDateString('pt-BR', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' }));
    },
    monthYear: function (date) {
        return capitalize(date.toLocaleDateString('pt-BR', { month: 'long', year: 'numeric' }));
    }
};

// ---------- task card (Home) ----------

function TaskCard(dto, home) {
    var self = this;
    self.id = dto.id;
    self.title = dto.title;
    self.description = dto.description;
    self.startAt = dto.startAt;
    self.recurrence = dto.recurrence;
    self.dayCount = dto.dayCount;
    self.streak = dto.streak;
    self.tags = dto.tags || [];
    self.completedAt = dto.completedAt;
    self.isCompleted = ko.observable(dto.isCompleted);

    self.toggle = function () {
        var next = !self.isCompleted();
        self.isCompleted(next); // optimistic
        api.setCompletion(self.id, home.dateKey(), next)
            .then(function () { home.load(); })
            .catch(function (err) {
                self.isCompleted(!next);
                alert('Could not update task: ' + err.message);
            });
    };
}

// ---------- Home ----------

function HomeViewModel(app) {
    var self = this;
    self.app = app;
    self.today = new Date();
    self.dateLabel = fmt.fullDate(self.today);
    self.weekdayLabel = fmt.weekday(self.today);

    self.tasks = ko.observableArray([]);
    self.pending = ko.computed(function () {
        return self.tasks().filter(function (t) { return !t.isCompleted(); });
    });
    self.done = ko.computed(function () {
        return self.tasks().filter(function (t) { return t.isCompleted(); });
    });

    self.dateKey = function () { return toDateKey(self.today); };

    self.load = function () {
        api.getToday(self.dateKey()).then(function (list) {
            self.tasks(list.map(function (dto) { return new TaskCard(dto, self); }));
        });
    };

    self.remove = function (card) {
        if (!confirm('Delete "' + card.title + '"? This removes its history too.')) return;
        api.deleteTask(card.id).then(function () { self.load(); });
    };

    // new task form
    self.showForm = ko.observable(false);
    self.nt = {
        title: ko.observable(''),
        description: ko.observable(''),
        startAt: ko.observable(toLocalInput(new Date())),
        recurrence: ko.observable('OneOff'),
        tagsText: ko.observable('')
    };

    self.openForm = function () {
        self.nt.title('');
        self.nt.description('');
        self.nt.startAt(toLocalInput(new Date()));
        self.nt.recurrence('OneOff');
        self.nt.tagsText('');
        self.showForm(true);
    };
    self.closeForm = function () { self.showForm(false); };

    self.save = function () {
        var title = self.nt.title().trim();
        if (!title) { alert('Title is required.'); return; }

        var tags = self.nt.tagsText().split(',')
            .map(function (s) { return s.trim(); })
            .filter(function (s) { return s.length > 0; });

        api.createTask({
            title: title,
            description: self.nt.description().trim() || null,
            startAt: self.nt.startAt(),
            recurrence: self.nt.recurrence(),
            tags: tags
        }).then(function () {
            self.closeForm();
            self.load();
            self.app.loadTags();
        }).catch(function (err) { alert('Could not create task: ' + err.message); });
    };
}

// ---------- History ----------

function HistoryViewModel(app) {
    var self = this;
    self.app = app;

    var today = new Date();
    var monthAgo = new Date();
    monthAgo.setDate(monthAgo.getDate() - 30);

    self.from = ko.observable(toDateKey(monthAgo));
    self.to = ko.observable(toDateKey(today));
    self.status = ko.observable('all');
    self.tag = ko.observable('');
    self.statuses = [
        { v: 'all', t: 'All' },
        { v: 'completed', t: 'Completed' },
        { v: 'pending', t: 'Pending' }
    ];

    self.days = ko.observableArray([]);
    self.loaded = ko.observable(false);

    self.load = function () {
        var params = [];
        if (self.from()) params.push('from=' + self.from());
        if (self.to()) params.push('to=' + self.to());
        if (self.status() && self.status() !== 'all') params.push('status=' + self.status());
        if (self.tag()) params.push('tag=' + encodeURIComponent(self.tag()));
        var q = params.length ? '?' + params.join('&') : '';

        api.getHistory(q).then(function (days) {
            self.days(days);
            self.loaded(true);
        });
    };
}

// ---------- Calendar ----------

function CalendarViewModel(app) {
    var self = this;
    self.app = app;

    var now = new Date();
    self.current = ko.observable(new Date(now.getFullYear(), now.getMonth(), 1));
    self.monthLabel = ko.computed(function () { return fmt.monthYear(self.current()); });
    self.weekdays = ['Dom', 'Seg', 'Ter', 'Qua', 'Qui', 'Sex', 'Sáb'];
    self.weeks = ko.observableArray([]);

    self.build = function (counts) {
        var cur = self.current();
        var year = cur.getFullYear();
        var month = cur.getMonth();
        var startPad = new Date(year, month, 1).getDay();
        var daysInMonth = new Date(year, month + 1, 0).getDate();
        var todayKey = toDateKey(new Date());

        // Blank padding cells must carry the full shape: the css binding reads
        // `isToday`/`count` for every cell, and Knockout throws a ReferenceError
        // if those identifiers are missing from the item.
        function blankCell() { return { blank: true, day: null, key: null, count: 0, isToday: false }; }

        var cells = [];
        for (var i = 0; i < startPad; i++) cells.push(blankCell());
        for (var d = 1; d <= daysInMonth; d++) {
            var key = toDateKey(new Date(year, month, d));
            cells.push({ blank: false, day: d, key: key, count: counts[key] || 0, isToday: key === todayKey });
        }
        while (cells.length % 7 !== 0) cells.push(blankCell());

        var weeks = [];
        for (var j = 0; j < cells.length; j += 7) weeks.push(cells.slice(j, j + 7));
        self.weeks(weeks);
    };

    self.load = function () {
        var cur = self.current();
        api.getCalendar(cur.getFullYear(), cur.getMonth() + 1).then(function (list) {
            var counts = {};
            list.forEach(function (x) { counts[x.date] = x.completedCount; });
            self.build(counts);
        });
    };

    self.prev = function () {
        var c = self.current();
        self.current(new Date(c.getFullYear(), c.getMonth() - 1, 1));
        self.load();
    };
    self.next = function () {
        var c = self.current();
        self.current(new Date(c.getFullYear(), c.getMonth() + 1, 1));
        self.load();
    };
}

// ---------- Root ----------

function AppViewModel() {
    var self = this;
    self.currentTab = ko.observable('home');
    self.tags = ko.observableArray([]);

    self.home = new HomeViewModel(self);
    self.history = new HistoryViewModel(self);
    self.calendar = new CalendarViewModel(self);

    self.loadTags = function () {
        api.getTags().then(function (tags) { self.tags(tags); });
    };

    self.go = function (tab) {
        self.currentTab(tab);
        if (tab === 'home') self.home.load();
        if (tab === 'history') self.history.load();
        if (tab === 'calendar') self.calendar.load();
    };

    // initial load
    self.loadTags();
    self.home.load();
}

document.addEventListener('DOMContentLoaded', function () {
    ko.applyBindings(new AppViewModel());
});
