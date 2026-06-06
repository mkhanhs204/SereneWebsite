/**
 * Commerce.js - AJAX and Interactivity for Lumiere Sleep
 */

const Commerce = {
    init() {
        this.initAddToCart();
        this.initCartActions();
        this.initPagination();
        this.initAnimations();
    },

    // --- TOAST NOTIFICATIONS ---
    showToast(message, type = 'success') {
        const toast = document.createElement('div');
        toast.className = `commerce-toast ${type}`;
        toast.innerHTML = `
            <span class="material-symbols-outlined">${type === 'success' ? 'check_circle' : 'error'}</span>
            <span>${message}</span>
        `;
        document.body.appendChild(toast);
        
        setTimeout(() => toast.classList.add('show'), 10);
        setTimeout(() => {
            toast.classList.remove('show');
            setTimeout(() => toast.remove(), 300);
        }, 3000);
    },

    // --- AJAX ADD TO CART ---
    initAddToCart() {
        document.addEventListener('submit', async (e) => {
            const form = e.target.closest('.ajax-add-to-cart');
            if (!form) return;

            e.preventDefault();
            const btn = form.querySelector('button[type="submit"]');
            const originalText = btn.innerHTML;
            
            try {
                btn.disabled = true;
                btn.innerHTML = '<span class="material-symbols-outlined anim-spin">progress_activity</span> Adding...';
                
                const formData = new FormData(form);
                const response = await fetch(form.action, {
                    method: 'POST',
                    body: formData,
                    headers: { 'X-Requested-With': 'XMLHttpRequest' }
                });

                if (response.ok) {
                    this.showToast('Item added to your bag!');
                    this.updateCartBadge();
                } else {
                    this.showToast('Could not add item. Please try again.', 'error');
                }
            } catch (err) {
                this.showToast('An error occurred.', 'error');
            } finally {
                btn.disabled = false;
                btn.innerHTML = originalText;
            }
        });
    },

    // --- CART ACTIONS (Update/Remove) ---
    initCartActions() {
        // Handle Quantity Changes via AJAX
        document.addEventListener('change', async (e) => {
            if (e.target.matches('.cart-qty-input')) {
                const form = e.target.closest('form');
                await this.submitCartUpdate(form);
            }
        });

        // Handle Remove via AJAX
        document.addEventListener('click', async (e) => {
            const removeBtn = e.target.closest('.ajax-cart-remove');
            if (removeBtn) {
                e.preventDefault();
                const form = removeBtn.closest('form');
                const row = removeBtn.closest('tr');
                
                row.style.opacity = '0.5';
                row.style.pointerEvents = 'none';

                const formData = new FormData(form);
                const response = await fetch(form.action, {
                    method: 'POST',
                    body: formData,
                    headers: { 'X-Requested-With': 'XMLHttpRequest' }
                });

                if (response.ok) {
                    row.style.transform = 'translateX(20px)';
                    row.style.opacity = '0';
                    setTimeout(() => {
                        row.remove();
                        this.refreshCartUI();
                    }, 300);
                    this.showToast('Item removed.');
                } else {
                    row.style.opacity = '1';
                    row.style.pointerEvents = 'all';
                    this.showToast('Could not remove item.', 'error');
                }
            }
        });
    },

    async submitCartUpdate(form) {
        const formData = new FormData(form);
        try {
            const response = await fetch(form.action, {
                method: 'POST',
                body: formData,
                headers: { 'X-Requested-With': 'XMLHttpRequest' }
            });
            if (response.ok) {
                this.refreshCartUI();
            }
        } catch (err) {
            console.error('Update failed', err);
        }
    },

    async refreshCartUI() {
        // Simple reload for now as partial updates depend on BE structure
        // But we can fetch the cart partial if BE supports it.
        // For now, let's just trigger a location reload to keep it simple but "smooth" with a fade
        document.querySelector('.commerce-page')?.classList.add('fade-out');
        setTimeout(() => location.reload(), 200);
    },

    updateCartBadge() {
        // This would fetch the current cart count from an API
        // For now, let's just increment if we can't fetch
        const badge = document.querySelector('.cart-badge');
        if (badge) {
            let count = parseInt(badge.textContent || '0');
            badge.textContent = count + 1;
            badge.classList.add('bump');
            setTimeout(() => badge.classList.remove('bump'), 300);
        }
    },

    // --- PAGINATION & FILTERING ---
    initPagination() {
        document.addEventListener('click', (e) => {
            const link = e.target.closest('.ajax-pagination a');
            if (!link) return;

            e.preventDefault();
            this.loadPage(link.href);
        });
    },

    async loadPage(url) {
        const container = document.querySelector('.ajax-content');
        if (!container) return;

        container.style.opacity = '0.5';
        try {
            const response = await fetch(url, {
                headers: { 'X-Requested-With': 'XMLHttpRequest' }
            });
            const html = await response.text();
            
            // Extract the relevant part from the response
            const parser = new DOMParser();
            const doc = parser.parseFromString(html, 'text/html');
            const newContent = doc.querySelector('.ajax-content').innerHTML;
            
            container.innerHTML = newContent;
            window.scrollTo({ top: 0, behavior: 'smooth' });
            
            // Update URL without reload
            window.history.pushState({}, '', url);
        } catch (err) {
            console.error('Load failed', err);
        } finally {
            container.style.opacity = '1';
            this.initAnimations(); // Re-init animations for new items
        }
    },

    // --- ANIMATIONS ---
    initAnimations() {
        const observerOptions = {
            threshold: 0.1,
            rootMargin: '0px 0px -50px 0px'
        };

        const observer = new IntersectionObserver((entries) => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    entry.target.classList.add('is-visible');
                    observer.unobserve(entry.target);
                }
            });
        }, observerOptions);

        document.querySelectorAll('.anim-reveal').forEach(el => observer.observe(el));
        this.initClientPagination();
    },

    initClientPagination() {
        const containers = document.querySelectorAll('[data-pagination="client"]');
        containers.forEach(container => {
            const items = container.querySelectorAll('.paginated-item');
            const pageSize = parseInt(container.dataset.pageSize || '10');
            const totalPages = Math.ceil(items.length / pageSize);
            
            if (totalPages <= 1) return;

            let currentPage = 1;
            const paginationWrapper = document.createElement('div');
            paginationWrapper.className = 'pagination-container';
            
            const render = (page) => {
                items.forEach((item, index) => {
                    item.style.display = (index >= (page - 1) * pageSize && index < page * pageSize) ? '' : 'none';
                });
                
                paginationWrapper.innerHTML = '';
                for (let i = 1; i <= totalPages; i++) {
                    const btn = document.createElement('button');
                    btn.className = `pagination-btn ${i === page ? 'active' : ''}`;
                    btn.textContent = i;
                    btn.onclick = () => render(i);
                    paginationWrapper.appendChild(btn);
                }
            };

            render(1);
            container.after(paginationWrapper);
        });
    }
};

document.addEventListener('DOMContentLoaded', () => Commerce.init());
