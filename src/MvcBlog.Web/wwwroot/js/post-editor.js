// Post editor: Quill for the content field, plus image uploads to /api/images.
(() => {
    'use strict';

    const form = document.getElementById('post-form');
    if (!form || typeof Quill === 'undefined') {
        return;
    }

    const contentInput = document.getElementById('Content');
    const featuredInput = document.getElementById('FeaturedImageUrl');
    const featuredFile = document.getElementById('featuredImageUpload');
    const featuredPreview = document.getElementById('featuredImagePreview');
    const uploadError = document.getElementById('uploadError');

    async function uploadImage(file) {
        const body = new FormData();
        body.append('file', file);
        const headers = {};
        const token = document.querySelector('meta[name="csrf-token"]')?.content;
        if (token) {
            headers['X-CSRF-TOKEN'] = token;
        }

        const response = await fetch('/api/images', { method: 'POST', body, headers, credentials: 'same-origin' });
        if (!response.ok) {
            const problem = await response.json().catch(() => null);
            throw new Error(problem?.errors?.file?.[0] ?? problem?.title ?? `Upload failed (${response.status})`);
        }

        return (await response.json()).url;
    }

    function showError(message) {
        if (uploadError) {
            uploadError.textContent = message ?? '';
        }
    }

    const quill = new Quill('#editor', {
        theme: 'snow',
        modules: {
            toolbar: {
                container: [
                    [{ header: [2, 3, false] }],
                    ['bold', 'italic', 'underline', 'strike'],
                    ['blockquote', 'code-block'],
                    [{ list: 'ordered' }, { list: 'bullet' }],
                    ['link', 'image'],
                    ['clean'],
                ],
                handlers: {
                    image() {
                        const picker = document.createElement('input');
                        picker.type = 'file';
                        picker.accept = 'image/jpeg,image/png,image/gif,image/webp';
                        picker.addEventListener('change', async () => {
                            const file = picker.files?.[0];
                            if (!file) {
                                return;
                            }
                            try {
                                showError();
                                const url = await uploadImage(file);
                                const range = quill.getSelection(true);
                                quill.insertEmbed(range.index, 'image', url, 'user');
                            } catch (error) {
                                showError(error.message);
                            }
                        });
                        picker.click();
                    },
                },
            },
        },
    });

    // The server-rendered value is attribute-encoded; Quill converts it to its own document model.
    if (contentInput.value) {
        quill.clipboard.dangerouslyPasteHTML(contentInput.value);
    }

    form.addEventListener('submit', () => {
        const isEmpty = quill.getText().trim().length === 0 && !quill.root.querySelector('img');
        // getSemanticHTML gives plain <ul>/<ol> lists; Quill 2.0.3 also turns every space into &nbsp;, which
        // would stop long lines from wrapping, so those are turned back into spaces.
        contentInput.value = isEmpty ? '' : quill.getSemanticHTML().replace(/&nbsp;|\u00a0/g, ' ');
    });

    featuredFile?.addEventListener('change', async () => {
        const file = featuredFile.files?.[0];
        if (!file) {
            return;
        }
        try {
            showError();
            const url = await uploadImage(file);
            featuredInput.value = url;
            featuredPreview.src = url;
            featuredPreview.hidden = false;
        } catch (error) {
            showError(error.message);
        }
    });
})();
