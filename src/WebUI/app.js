const API = {
  identity: 'http://localhost:5003',
  catalog:  'http://localhost:5001',
  booking:  'http://localhost:5002',
};

let token = localStorage.getItem('token') || null;
let currentUser = JSON.parse(localStorage.getItem('user') || 'null');
let allBooks = [];
let reservingBook = null;

// ── AUTH ──────────────────────────────────────────────────────

function switchTab(tab) {
  document.querySelectorAll('.auth-tab').forEach((t, i) => {
    t.classList.toggle('active', (i === 0) === (tab === 'login'));
  });
  document.getElementById('login-form').classList.toggle('hidden', tab !== 'login');
  document.getElementById('register-form').classList.toggle('hidden', tab !== 'register');
}

async function login(e) {
  e.preventDefault();
  const email = document.getElementById('login-email').value;
  const password = document.getElementById('login-password').value;
  const errEl = document.getElementById('login-error');
  errEl.textContent = '';

  try {
    const res = await fetch(`${API.identity}/api/Auth/login`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email, password })
    });
    if (!res.ok) throw new Error('Invalid credentials');
    const data = await res.json();
    saveSession(data);
    initApp();
  } catch (err) {
    errEl.textContent = err.message;
  }
}

async function register(e) {
  e.preventDefault();
  const username = document.getElementById('reg-username').value;
  const email = document.getElementById('reg-email').value;
  const password = document.getElementById('reg-password').value;
  const errEl = document.getElementById('reg-error');
  errEl.textContent = '';

  try {
    const res = await fetch(`${API.identity}/api/Auth/register`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ username, email, password })
    });
    if (!res.ok) {
      const err = await res.json();
      throw new Error(err.message || 'Registration failed');
    }
    const data = await res.json();
    saveSession(data);
    initApp();
  } catch (err) {
    errEl.textContent = err.message;
  }
}

function saveSession(data) {
  token = data.token;
  currentUser = { username: data.username, role: data.role };
  localStorage.setItem('token', token);
  localStorage.setItem('user', JSON.stringify(currentUser));
}

function logout() {
  token = null;
  currentUser = null;
  localStorage.removeItem('token');
  localStorage.removeItem('user');
  document.getElementById('app').classList.add('hidden');
  document.getElementById('auth-screen').classList.remove('hidden');
}

// ── APP INIT ──────────────────────────────────────────────────

function initApp() {
  document.getElementById('auth-screen').classList.add('hidden');
  document.getElementById('app').classList.remove('hidden');

  document.getElementById('user-name').textContent = currentUser.username;
  document.getElementById('user-role').textContent = currentUser.role;
  document.getElementById('user-avatar').textContent = currentUser.username[0].toUpperCase();

  if (currentUser.role === 'Admin') {
    document.querySelectorAll('.admin-only').forEach(el => el.classList.remove('hidden'));
  }

  showPage('catalog');
}

function showPage(page) {
  document.querySelectorAll('.page').forEach(p => p.classList.add('hidden'));
  document.querySelectorAll('.nav-item').forEach(n => n.classList.remove('active'));

  document.getElementById(`page-${page}`).classList.remove('hidden');
  document.querySelectorAll('.nav-item').forEach(n => {
    if (n.getAttribute('onclick')?.includes(page)) n.classList.add('active');
  });

  if (page === 'catalog') loadBooks();
  if (page === 'my-books') loadMyBookings();
  if (page === 'admin') loadAdminBooks();
}

// ── CATALOG ───────────────────────────────────────────────────

async function loadBooks() {
  const grid = document.getElementById('books-grid');
  grid.innerHTML = '<div class="loading">Loading books...</div>';

  try {
    const res = await fetch(`${API.catalog}/api/Books?pageSize=50`, {
      headers: { Authorization: `Bearer ${token}` }
    });
    allBooks = await res.json();
    renderBooks(allBooks);
  } catch {
    grid.innerHTML = '<div class="loading">Failed to load books.</div>';
  }
}

function filterBooks() {
  const title = document.getElementById('search-title').value.toLowerCase();
  const author = document.getElementById('search-author').value.toLowerCase();
  const genre = document.getElementById('search-genre').value.toLowerCase();
  const availOnly = document.getElementById('available-only').checked;

  const filtered = allBooks.filter(b => {
    return (!title || b.title.toLowerCase().includes(title))
      && (!author || b.author.toLowerCase().includes(author))
      && (!genre || b.genre.toLowerCase() === genre)
      && (!availOnly || b.availableCopies > 0);
  });

  renderBooks(filtered);
}

function renderBooks(books) {
  const grid = document.getElementById('books-grid');
  if (!books.length) {
    grid.innerHTML = '<div class="empty">No books found.</div>';
    return;
  }

  grid.innerHTML = books.map(b => `
    <div class="book-card">
      <div class="book-genre">${b.genre}</div>
      <div class="book-title">${b.title}</div>
      <div class="book-author">by ${b.author}</div>
      <div class="book-meta">
        <span>📅 ${b.publishedYear}</span>
        <span>📋 ISBN ${b.isbn || 'N/A'}</span>
      </div>
      <div class="book-availability">
        <div class="avail-dot ${b.availableCopies > 0 ? 'green' : 'red'}"></div>
        ${b.availableCopies > 0
          ? `${b.availableCopies} of ${b.totalCopies} available`
          : 'Not available'}
      </div>
      <div class="book-actions">
        <button class="btn-reserve"
          ${b.availableCopies === 0 ? 'disabled' : ''}
          onclick="openReserve('${b.id}', '${escHtml(b.title)}')">
          Reserve
        </button>
        ${currentUser.role === 'Admin' ? `
          <button class="btn-delete" onclick="deleteBook('${b.id}')">🗑</button>
        ` : ''}
      </div>
    </div>
  `).join('');
}

// ── RESERVE ───────────────────────────────────────────────────

function openReserve(bookId, bookTitle) {
  reservingBook = { id: bookId, title: bookTitle };
  document.getElementById('reserve-book-title').textContent = bookTitle;
  document.getElementById('reserve-days').value = 14;
  document.getElementById('days-label').textContent = 14;
  document.getElementById('reserve-error').textContent = '';
  document.getElementById('modal-reserve').classList.remove('hidden');
}

function updateDaysLabel() {
  document.getElementById('days-label').textContent =
    document.getElementById('reserve-days').value;
}

async function confirmReserve() {
  const days = parseInt(document.getElementById('reserve-days').value);
  const errEl = document.getElementById('reserve-error');
  errEl.textContent = '';

  try {
    const res = await fetch(`${API.booking}/api/Bookings`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        Authorization: `Bearer ${token}`
      },
      body: JSON.stringify({
        bookId: reservingBook.id,
        bookTitle: reservingBook.title,
        durationDays: days
      })
    });

    if (!res.ok) {
      const err = await res.json();
      throw new Error(err.message || 'Reservation failed');
    }

    closeModal('modal-reserve');
    showToast(`"${reservingBook.title}" reserved for ${days} days!`, 'success');
    loadBooks();
  } catch (err) {
    errEl.textContent = err.message;
  }
}

// ── MY BOOKINGS ───────────────────────────────────────────────

async function loadMyBookings() {
  const list = document.getElementById('my-bookings-list');
  list.innerHTML = '<div class="loading">Loading your bookings...</div>';

  try {
    const res = await fetch(`${API.booking}/api/Bookings/my`, {
      headers: { Authorization: `Bearer ${token}` }
    });
    const bookings = await res.json();
    renderMyBookings(bookings);
  } catch {
    list.innerHTML = '<div class="loading">Failed to load bookings.</div>';
  }
}

function renderMyBookings(bookings) {
  const list = document.getElementById('my-bookings-list');
  if (!bookings.length) {
    list.innerHTML = '<div class="empty">You have no bookings yet. Go reserve a book!</div>';
    return;
  }

  list.innerHTML = bookings.map(b => {
    const due = new Date(b.dueDate).toLocaleDateString();
    const reserved = new Date(b.reservedAt).toLocaleDateString();
    const statusClass = `status-${b.status.toLowerCase()}`;
    const isActive = b.status === 'Active' || b.status === 'Overdue';

    return `
      <div class="booking-card">
        <div class="booking-icon">📖</div>
        <div class="booking-info">
          <div class="booking-title">${b.bookTitle}</div>
          <div class="booking-dates">Reserved: ${reserved} · Due: ${due}</div>
        </div>
        <div class="booking-status ${statusClass}">${b.status}</div>
        ${isActive ? `
          <button class="btn-return" onclick="returnBook('${b.id}', '${escHtml(b.bookTitle)}')">
            Return
          </button>
        ` : ''}
      </div>
    `;
  }).join('');
}

async function returnBook(bookingId, bookTitle) {
  try {
    const res = await fetch(`${API.booking}/api/Bookings/${bookingId}/return`, {
      method: 'POST',
      headers: { Authorization: `Bearer ${token}` }
    });
    if (!res.ok) throw new Error('Return failed');
    showToast(`"${bookTitle}" returned successfully`, 'success');
    loadMyBookings();
  } catch (err) {
    showToast(err.message, 'error');
  }
}

// ── ADMIN ─────────────────────────────────────────────────────

async function loadAdminBooks() {
  const list = document.getElementById('admin-books-list');
  list.innerHTML = '<div class="loading">Loading...</div>';

  try {
    const res = await fetch(`${API.catalog}/api/Books?pageSize=100`, {
      headers: { Authorization: `Bearer ${token}` }
    });
    const books = await res.json();

    list.innerHTML = books.map(b => `
      <div class="admin-row">
        <div class="admin-row-title">${b.title}</div>
        <div class="admin-row-meta">${b.author}</div>
        <div class="admin-row-meta">${b.genre}</div>
        <div class="admin-row-meta">${b.availableCopies}/${b.totalCopies} copies</div>
        <button class="btn-delete" onclick="deleteBook('${b.id}')">Delete</button>
      </div>
    `).join('');
  } catch {
    list.innerHTML = '<div class="loading">Failed to load.</div>';
  }
}

function openAddBook() {
  document.getElementById('modal-add-book').classList.remove('hidden');
}

async function submitAddBook() {
  const errEl = document.getElementById('add-book-error');
  errEl.textContent = '';

  const body = {
    title: document.getElementById('new-title').value,
    author: document.getElementById('new-author').value,
    genre: document.getElementById('new-genre').value,
    isbn: document.getElementById('new-isbn').value,
    publishedYear: parseInt(document.getElementById('new-year').value),
    totalCopies: parseInt(document.getElementById('new-copies').value),
    description: document.getElementById('new-desc').value,
  };

  try {
    const res = await fetch(`${API.catalog}/api/Books`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        Authorization: `Bearer ${token}`
      },
      body: JSON.stringify(body)
    });
    if (!res.ok) throw new Error('Failed to add book');
    closeModal('modal-add-book');
    showToast(`"${body.title}" added to catalog`, 'success');
    loadBooks();
    loadAdminBooks();
  } catch (err) {
    errEl.textContent = err.message;
  }
}

async function deleteBook(id) {
  if (!confirm('Delete this book?')) return;
  try {
    await fetch(`${API.catalog}/api/Books/${id}`, {
      method: 'DELETE',
      headers: { Authorization: `Bearer ${token}` }
    });
    showToast('Book deleted', 'success');
    loadBooks();
    loadAdminBooks();
  } catch {
    showToast('Delete failed', 'error');
  }
}

// ── UTILS ─────────────────────────────────────────────────────

function closeModal(id) {
  document.getElementById(id).classList.add('hidden');
}

function showToast(msg, type = 'success') {
  const t = document.getElementById('toast');
  t.textContent = msg;
  t.className = `toast ${type}`;
  t.classList.remove('hidden');
  setTimeout(() => t.classList.add('hidden'), 3500);
}

function escHtml(str) {
  return str.replace(/'/g, "\\'").replace(/"/g, '&quot;');
}

// ── BOOT ──────────────────────────────────────────────────────

if (token && currentUser) {
  initApp();
}
