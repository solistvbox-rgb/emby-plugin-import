define(['baseView'], function (BaseView) {
    'use strict';

    var DATE_OPTIONS = { year: 'numeric', month: 'numeric', day: 'numeric' };
    var RESTART_TEXT ='Restart Emby Server now? Active playback will be interrupted.';

    function View(view, params) {
        BaseView.apply(this, arguments);
        var page = view;

        function byId(id) { return page.querySelector('#' + id); }

        function errText(err) {
            return (err && err.message) || String(err);
        }

        function showMsg(type, text) {
            var el = byId('msg');
            el.className = 'pi-msg ' + type;
            el.textContent = text;
        }

        function asJson(response) {
            return (response && typeof response.json === 'function') ? response.json() : response;
        }

        function formatSize(bytes) {
            if (bytes >= 1024 * 1024) { return (bytes / 1024 / 1024).toFixed(1) + ' MB'; }
            return Math.max(1, Math.round(bytes / 1024)) + ' KB';
        }

        var dateTimePromise;

        function loadDateTime() {
            if (!dateTimePromise) {
                dateTimePromise = new Promise(function (resolve) {
                    require(['datetime'], function (module) {
                        resolve(module.default || module);
                    }, function () {
                        resolve(null);
                    });
                });
            }
            return dateTimePromise;
        }

        function makeRow(className, cells) {
            var row = document.createElement('div');
            row.className = className;
            cells.forEach(function (cell) {
                var span = document.createElement('span');
                span.className = cell[0];
                span.textContent = cell[1];
                row.appendChild(span);
            });
            return row;
        }

        function loadFiles() {
            return ApiClient.ajax({
                type: 'GET',
                url: ApiClient.getUrl('PluginImport/Files'),
                dataType: 'json'
            }).then(asJson).then(function (files) {
                var list = byId('fileList');
                list.innerHTML = '';
                files = files || [];
                if (!files.length) {
                    var empty = document.createElement('div');
                    empty.className = 'pi-empty';
                    empty.textContent = 'No DLL files found.';
                    list.appendChild(empty);
                    return;
                }
                list.appendChild(makeRow('pi-row pi-head', [
                    ['', 'File'], ['', 'Version'], ['pi-right', 'Size'], ['pi-right', 'Modified']
                ]));
                return loadDateTime().then(function (dt) {
                    files.forEach(function (f) {
                        var modified = new Date(f.LastModifiedUtc);
                        var row = makeRow('pi-row', [
                            ['pi-row-name', f.FileName],
                            ['pi-row-meta', f.Version || '–'],
                            ['pi-row-meta pi-right', formatSize(f.SizeBytes)],
                            ['pi-row-meta pi-right', dt ? dt.toLocaleDateString(modified, DATE_OPTIONS) : modified.toLocaleDateString()]
                        ]);
                        row.lastChild.title = dt ? dt.toLocaleString(modified) : modified.toLocaleString();
                        list.appendChild(row);
                    });
                });
            }, function (err) {
                showMsg('err', 'Could not load the file list: ' + errText(err));
            });
        }

        function readFileAsBase64(file) {
            return new Promise(function (resolve, reject) {
                var reader = new FileReader();
                reader.onload = function () {
                    var result = String(reader.result || '');
                    resolve(result.substring(result.indexOf(',') + 1));
                };
                reader.onerror = function () { reject(reader.error); };
                reader.readAsDataURL(file);
            });
        }

        function uploadFiles(files) {
            if (!files.length) {
                return;
            }
            showMsg('info', 'Uploading ' + files.length + ' file(s)…');

            var chain = Promise.resolve();
            var ok = [];
            var failures = [];

            files.forEach(function (file) {
                chain = chain.then(function () {
                    if (!/\.dll$/i.test(file.name)) {
                        failures.push(file.name + ': not a .dll file.');
                        return;
                    }
                    return readFileAsBase64(file).then(function (base64) {
                        return ApiClient.ajax({
                            type: 'POST',
                            url: ApiClient.getUrl('PluginImport/Upload'),
                            data: JSON.stringify({ FileName: file.name, ContentBase64: base64 }),
                            contentType: 'application/json',
                            dataType: 'json'
                        }).then(asJson).then(function (result) {
                            if (!result || result.Success === false) {
                                failures.push(file.name + ': ' + ((result && result.ErrorMessage) || 'unknown error.'));
                            } else {
                                ok.push(file.name + (result.Replaced ? ' (replaced)' : ''));
                            }
                        }, function (err) {
                            failures.push(file.name + ': server error - ' + errText(err));
                        });
                    }, function () {
                        failures.push(file.name + ': could not read file.');
                    });
                });
            });

            chain.then(function () {
                loadFiles();
                var text = ok.length
                    ? ok.length + ' imported: ' + ok.join(', ') + '. Restart Emby to load the new plugin(s).'
                    : 'Nothing imported.';
                if (failures.length) {
                    showMsg('err', text + ' Errors: ' + failures.join(' | '));
                } else {
                    showMsg('ok', text);
                }
            });
        }

        function askRestart() {
            return new Promise(function (resolve, reject) {
                require(['confirm'], function (confirm) {
                    confirm({
                        title: 'Restart Emby',
                        text: RESTART_TEXT,
                        confirmText: 'Restart',
                        primary: 'cancel'
                    }).then(resolve, reject);
                }, function () {
                    if (window.confirm(RESTART_TEXT)) { resolve(); } else { reject(); }
                });
            });
        }

        function doRestart() {
            require(['serverRestartDialog'], function (module) {
                var ServerRestartDialog = module.default || module;
                new ServerRestartDialog({ apiClient: ApiClient }).show();
            }, restartWithoutDialog);
        }

        function restartWithoutDialog() {
            showMsg('info', 'Restarting Emby…');
            var call = (typeof ApiClient.restartServer === 'function')
                ? ApiClient.restartServer()
                : ApiClient.ajax({ type: 'POST', url: ApiClient.getUrl('System/Restart') });
            Promise.resolve(call).then(function () {
                showMsg('ok', 'Restart triggered. The page will be available again shortly.');
            }, function (err) {
                showMsg('err', 'Restart failed: ' + errText(err));
            });
        }

        byId('btnImport').addEventListener('click', function () {
            byId('fileInput').click();
        });

        byId('fileInput').addEventListener('change', function (e) {
            var files = Array.prototype.slice.call(e.target.files || []);
            e.target.value = '';
            uploadFiles(files);
        });

        byId('btnRestart').addEventListener('click', function () {
            askRestart().then(doRestart, function () { });
        });

        this.onResume = function () {
            BaseView.prototype.onResume.apply(this, arguments);
            loadFiles();
        };

        loadFiles();
    }

    View.prototype = Object.create(BaseView.prototype);
    View.prototype.constructor = View;

    return View;
});
