// Like and unlike a post. The server takes the user from the auth cookie and checks the antiforgery header.
(() => {
    'use strict';

    const button = document.getElementById('likeButton');
    const total = document.getElementById('totalLikes');
    if (!button || !total) {
        return;
    }

    const token = document.querySelector('meta[name="csrf-token"]')?.content ?? '';

    function render(state) {
        total.textContent = state.totalLikes;
        const label = document.getElementById('likesLabel');
        if (label) {
            label.textContent = state.totalLikes === 1 ? 'like' : 'likes';
        }
        button.setAttribute('aria-pressed', state.liked ? 'true' : 'false');
        button.querySelector('i').className = state.liked ? 'bi bi-hand-thumbs-up-fill' : 'bi bi-hand-thumbs-up';
        button.querySelector('.like-label').textContent = state.liked ? 'Liked' : 'Like';
    }

    button.addEventListener('click', async () => {
        const liked = button.getAttribute('aria-pressed') === 'true';
        button.disabled = true;
        try {
            const response = await fetch(button.dataset.url, {
                method: liked ? 'DELETE' : 'POST',
                headers: { 'X-CSRF-TOKEN': token, Accept: 'application/json' },
                credentials: 'same-origin',
            });
            if (response.ok) {
                render(await response.json());
            }
        } finally {
            button.disabled = false;
        }
    });
})();
