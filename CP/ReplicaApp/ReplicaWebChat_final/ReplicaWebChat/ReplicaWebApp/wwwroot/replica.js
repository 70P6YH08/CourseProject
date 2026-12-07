window.replica = {
    preferences() {
        try
        {
            return [
                localStorage.getItem('replica.theme') || 'base',
                localStorage.getItem('replica.size') || '100'
            ];
        }
        catch
        {
            return ['base','100'];
        }
    },

    theme(value, remember) {
        const root = document.documentElement;
        for (const classListElem of [...root.classList])
            if (classListElem.startsWith('theme--'))
                root.classList.remove(classListElem);

        root.classList.add('theme--' + value);

        if (remember)
            try
            {
                localStorage.setItem('replica.theme', value);
            }
            catch { }
    },

    size(value) {
        if (!['80', '100', '130'].includes(value))
            value = '100';

        document.documentElement.style.fontSize = value + '%';

        try
        {
            localStorage.setItem('replica.size', value);
        }
        catch {}
    },

    scroll(force) {
        const list = document.querySelector('.message-list');
        if (list && (force || list.dataset.follow !== 'false'))
            list.scrollTop = list.scrollHeight;
    },

    logout() {
        document.getElementById('logout-form').requestSubmit();
    }
};

const [initialTheme, initialSize] = replica.preferences();
replica.theme(initialTheme, false);
replica.size(initialSize);

document.addEventListener('scroll', e =>
{
    const list = e.target;
    if (list.classList?.contains('message-list'))
        list.dataset.follow = String(list.scrollHeight - list.scrollTop - list.clientHeight < 60);
}, true);
